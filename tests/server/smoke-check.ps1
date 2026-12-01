$ErrorActionPreference = 'Stop'
$workspace = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousLogLevel = $env:Logging__LogLevel__Default
$previousConnection = $env:ConnectionStrings__CeldDatabase
$temporaryDatabase = Join-Path $env:TEMP "celd-smoke-$PID.db"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Logging__LogLevel__Default = 'Warning'
$env:ConnectionStrings__CeldDatabase = "Data Source=$temporaryDatabase"

function Assert-Status([scriptblock]$Request, [int]$ExpectedStatus) {
	try {
		& $Request | Out-Null
	}
	catch {
		if ($_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq $ExpectedStatus) {
			return
		}

		throw
	}

	throw "Expected HTTP $ExpectedStatus, but the request succeeded."
}

Push-Location $workspace
try {
	dotnet build CELD.sln
	if ($LASTEXITCODE -ne 0) {
		throw 'The CELD solution did not build.'
	}

	$server = Start-Process -FilePath dotnet `
		-ArgumentList @('src/server/bin/Debug/net9.0/CELD.Server.dll', '--urls', 'http://localhost:5000') `
		-PassThru -NoNewWindow

	try {
		$ready = $false
		for ($attempt = 0; $attempt -lt 500 -and -not $ready; $attempt++) {
			try {
				Invoke-RestMethod 'http://localhost:5000/api/health' -TimeoutSec 1 | Out-Null
				$ready = $true
			}
			catch {
			}
		}

		if (-not $ready) {
			throw 'The CELD API did not start.'
		}

		$studentSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		$csrf = Invoke-RestMethod 'http://localhost:5000/api/auth/csrf' -WebSession $studentSession
		$studentHeaders = @{ 'X-CSRF-TOKEN' = $csrf.token }
		$studentLogin = @{ email = 'student@celd.edu'; password = 'Student123!' } | ConvertTo-Json
		Invoke-RestMethod 'http://localhost:5000/api/auth/sign-in' `
			-Method Post -WebSession $studentSession -Headers $studentHeaders `
			-ContentType 'application/json' -Body $studentLogin | Out-Null
		$csrf = Invoke-RestMethod 'http://localhost:5000/api/auth/csrf' -WebSession $studentSession
		$studentHeaders = @{ 'X-CSRF-TOKEN' = $csrf.token }

		Assert-Status {
			Invoke-RestMethod 'http://localhost:5000/api/staff/reservations' -WebSession $studentSession
		} 403

		$availableItems = @(Invoke-RestMethod 'http://localhost:5000/api/equipment' -WebSession $studentSession |
			Where-Object { $_.isAvailable })
		if ($availableItems.Count -lt 1) {
			throw 'The smoke check needs one available equipment item.'
		}

		$equipmentItemId = [int](@($availableItems | ForEach-Object { $_.id })[0])
		$reserveBody = @{ equipmentItemId = $equipmentItemId } | ConvertTo-Json
		$reservation = Invoke-RestMethod 'http://localhost:5000/api/reservations' `
			-Method Post -WebSession $studentSession -Headers $studentHeaders `
			-ContentType 'application/json' -Body $reserveBody
		if ($reservation.status -ne 'Reserved' -or $reservation.history.Count -ne 1) {
			throw 'Reservation and initial history were not persisted.'
		}

		Assert-Status {
			Invoke-RestMethod 'http://localhost:5000/api/reservations' `
				-Method Post -WebSession $studentSession -Headers $studentHeaders `
				-ContentType 'application/json' -Body $reserveBody
		} 409

		Assert-Status {
			Invoke-RestMethod 'http://localhost:5000/api/reservations' `
				-Method Post -WebSession $studentSession -Headers $studentHeaders `
				-ContentType 'application/json' -Body '{"equipmentItemId":[]}'
		} 400

		$staffSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		$staffCsrf = Invoke-RestMethod 'http://localhost:5000/api/auth/csrf' -WebSession $staffSession
		$staffHeaders = @{ 'X-CSRF-TOKEN' = $staffCsrf.token }
		$staffLogin = @{ email = 'staff@celd.edu'; password = 'Staff123!' } | ConvertTo-Json
		Invoke-RestMethod 'http://localhost:5000/api/auth/sign-in' `
			-Method Post -WebSession $staffSession -Headers $staffHeaders `
			-ContentType 'application/json' -Body $staffLogin | Out-Null
		$staffCsrf = Invoke-RestMethod 'http://localhost:5000/api/auth/csrf' -WebSession $staffSession
		$staffHeaders = @{ 'X-CSRF-TOKEN' = $staffCsrf.token }

		$pickup = Invoke-RestMethod "http://localhost:5000/api/staff/reservations/$($reservation.id)/pickup" `
			-Method Post -WebSession $staffSession -Headers $staffHeaders
		if ($pickup.status -ne 'CheckedOut' -or $pickup.history.Count -ne 2) {
			throw 'Pickup state and history were not saved together.'
		}

		$returned = Invoke-RestMethod "http://localhost:5000/api/staff/reservations/$($reservation.id)/return" `
			-Method Post -WebSession $staffSession -Headers $staffHeaders
		if ($returned.status -ne 'Returned' -or $returned.history.Count -ne 3) {
			throw 'Return state and history were not saved together.'
		}

		Assert-Status {
			Invoke-RestMethod "http://localhost:5000/api/staff/reservations/$($reservation.id)/return" `
				-Method Post -WebSession $staffSession -Headers $staffHeaders
		} 409

		$cancelBody = @{ equipmentItemId = $equipmentItemId } | ConvertTo-Json
		$cancelReservation = Invoke-RestMethod 'http://localhost:5000/api/reservations' `
			-Method Post -WebSession $studentSession -Headers $studentHeaders `
			-ContentType 'application/json' -Body $cancelBody
		$cancelled = Invoke-RestMethod "http://localhost:5000/api/reservations/$($cancelReservation.id)/cancel" `
			-Method Post -WebSession $studentSession -Headers $studentHeaders
		if ($cancelled.status -ne 'Cancelled' -or $cancelled.history.Count -ne 2) {
			throw 'Cancellation state and history were not saved together.'
		}

		Write-Output 'PASS: authentication, role checks, CSRF, reservation uniqueness, cancellation, pickup, return, and history persistence.'
	}
	finally {
		if ($server -and -not $server.HasExited) {
			Stop-Process -Id $server.Id -Force
		}
	}
}
finally {
	Pop-Location
	$env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
	$env:Logging__LogLevel__Default = $previousLogLevel
	$env:ConnectionStrings__CeldDatabase = $previousConnection
	Remove-Item $temporaryDatabase, "$temporaryDatabase-shm", "$temporaryDatabase-wal" -ErrorAction SilentlyContinue
}