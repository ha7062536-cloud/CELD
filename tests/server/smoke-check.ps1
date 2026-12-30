
param(
	[int]$Port = 5000,
	[string]$Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'
$workspace = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousLogLevel = $env:Logging__LogLevel__Default
$previousMicrosoftLogLevel = $env:Logging__LogLevel__Microsoft
$previousConnection = $env:ConnectionStrings__CeldDatabase
$previousStudentPassword = $env:CELD_SEED_STUDENT_PASSWORD
$previousSecondStudentPassword = $env:CELD_SEED_STUDENT2_PASSWORD
$previousStaffPassword = $env:CELD_SEED_STAFF_PASSWORD
$studentPassword = [Guid]::NewGuid().ToString('N') + 'aA1!'
$secondStudentPassword = [Guid]::NewGuid().ToString('N') + 'bB2!'
$staffPassword = [Guid]::NewGuid().ToString('N') + 'cC3!'
$temporaryDatabase = Join-Path ([System.IO.Path]::GetTempPath()) "celd-smoke-$PID.db"
$baseUrl = "http://localhost:$Port"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Logging__LogLevel__Default = 'Warning'
$env:Logging__LogLevel__Microsoft = 'Critical'
$env:ConnectionStrings__CeldDatabase = "Data Source=$temporaryDatabase"
$env:CELD_SEED_STUDENT_PASSWORD = $studentPassword
$env:CELD_SEED_STUDENT2_PASSWORD = $secondStudentPassword
$env:CELD_SEED_STAFF_PASSWORD = $staffPassword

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

function Get-CsrfToken($Session) {
	$response = Invoke-RestMethod "$baseUrl/api/auth/csrf-token" -WebSession $Session
	return $response.requestToken
}

function Sign-In($Session, [string]$Email, [string]$Password) {
	$token = Get-CsrfToken $Session
	$body = @{ email = $Email; password = $Password } | ConvertTo-Json
	Invoke-RestMethod "$baseUrl/api/auth/sign-in" `
		-Method Post -WebSession $Session `
		-Headers @{ 'X-CSRF-TOKEN' = $token } `
		-ContentType 'application/json' -Body $body | Out-Null
}

Push-Location $workspace
try {
	dotnet build CELD.csproj --configuration $Configuration -p:RestoreLockedMode=true
	if ($LASTEXITCODE -ne 0) {
		throw 'The CELD solution did not build.'
	}

	$serverStdoutLog = Join-Path ([System.IO.Path]::GetTempPath()) "celd-smoke-$PID.stdout.log"
	$serverStderrLog = Join-Path ([System.IO.Path]::GetTempPath()) "celd-smoke-$PID.stderr.log"
	Remove-Item $serverStdoutLog, $serverStderrLog -ErrorAction SilentlyContinue

	$server = Start-Process -FilePath dotnet `
		-ArgumentList @("bin/$Configuration/net10.0/CELD.dll", '--urls', $baseUrl) `
		-PassThru -NoNewWindow `
		-RedirectStandardOutput $serverStdoutLog `
		-RedirectStandardError $serverStderrLog

	try {
		$ready = $false
		$lastHealthError = $null
		for ($attempt = 0; $attempt -lt 500 -and -not $ready; $attempt++) {
			if ($server.HasExited) { break }
			try {
				Invoke-RestMethod "$baseUrl/api/health" -TimeoutSec 1 | Out-Null
				$ready = $true
			}
			catch {
				$lastHealthError = $_.Exception.Message
				Start-Sleep -Milliseconds 200
			}
		}

		if (-not $ready) {
			$stdout = if (Test-Path $serverStdoutLog) { Get-Content $serverStdoutLog -Raw } else { '(no stdout captured)' }
			$stderr = if (Test-Path $serverStderrLog) { Get-Content $serverStderrLog -Raw } else { '(no stderr captured)' }
			$exitDetails = if ($server.HasExited) { "Process exit code: $($server.ExitCode)." } else { 'Process remained running but health endpoint did not become ready.' }
			throw "The CELD API did not start. $exitDetails`nLast health-check error: $lastHealthError`n--- STDOUT ---`n$stdout`n--- STDERR ---`n$stderr"
		}

		$anonymousSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		$loginBody = @{ email = 'student@celd.edu'; password = $studentPassword } | ConvertTo-Json
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/auth/sign-in" -Method Post `
				-WebSession $anonymousSession -ContentType 'application/json' -Body $loginBody
		} -ExpectedStatus 400
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/auth/sign-in" -Method Post `
				-WebSession $anonymousSession -Headers @{ 'X-CSRF-TOKEN' = 'invalid-token' } `
				-ContentType 'application/json' -Body $loginBody
		} -ExpectedStatus 400

		$invalidCredentialsSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		$invalidCredentialsToken = Get-CsrfToken $invalidCredentialsSession
		$invalidCredentialsBody = @{ email = 'missing@celd.edu'; password = $studentPassword } | ConvertTo-Json
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/auth/sign-in" -Method Post `
				-WebSession $invalidCredentialsSession `
				-Headers @{ 'X-CSRF-TOKEN' = $invalidCredentialsToken } `
				-ContentType 'application/json' -Body $invalidCredentialsBody
		} -ExpectedStatus 401

		$studentSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		Sign-In $studentSession 'student@celd.edu' $studentPassword

		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/staff/reservations" -WebSession $studentSession
		} -ExpectedStatus 403

		$availableItems = @(Invoke-RestMethod "$baseUrl/api/equipment" -WebSession $studentSession |
			Where-Object { $_.isAvailable })
		if ($availableItems.Count -lt 1) {
			throw 'The smoke check needs one available equipment item.'
		}
		$caseInsensitiveSearch = @(Invoke-RestMethod "$baseUrl/api/equipment?q=dIGITAL%20cAMERA")
		if (-not ($caseInsensitiveSearch | Where-Object { $_.name -eq 'Digital Camera' })) {
			throw 'Catalog search did not match item names case-insensitively.'
		}

		$equipmentItemId = [int](@($availableItems | ForEach-Object { $_.id })[0])
		$reserveBody = @{ equipmentItemId = $equipmentItemId } | ConvertTo-Json
		$studentCsrfToken = Get-CsrfToken $studentSession
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations" `
				-Method Post -WebSession $studentSession `
				-Headers @{ 'X-CSRF-TOKEN' = 'invalid-token' } `
				-ContentType 'application/json' -Body $reserveBody
		} -ExpectedStatus 400
		$reservation = Invoke-RestMethod "$baseUrl/api/reservations" `
			-Method Post -WebSession $studentSession `
			-Headers @{ 'X-CSRF-TOKEN' = $studentCsrfToken } `
			-ContentType 'application/json' -Body $reserveBody
		if ($reservation.status -ne 'Reserved' -or $reservation.history.Count -ne 1) {
			throw 'Reservation and initial history were not persisted.'
		}
		$reservedItem = Invoke-RestMethod "$baseUrl/api/equipment/$equipmentItemId"
		if ($reservedItem.isAvailable) {
			throw 'The item remained Available after a successful reservation.'
		}

		$studentSession.Headers.Remove('X-CSRF-TOKEN') | Out-Null
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations" `
				-Method Post -WebSession $studentSession `
				-ContentType 'application/json' -Body $reserveBody
		} -ExpectedStatus 400

		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations" `
				-Method Post -WebSession $studentSession `
				-Headers @{ 'X-CSRF-TOKEN' = (Get-CsrfToken $studentSession) } `
				-ContentType 'application/json' -Body $reserveBody
		} -ExpectedStatus 409

		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations" `
				-Method Post -WebSession $studentSession `
				-Headers @{ 'X-CSRF-TOKEN' = (Get-CsrfToken $studentSession) } `
				-ContentType 'application/json' -Body '{"equipmentItemId":[]}'
		} -ExpectedStatus 400
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/staff/reservations/$($reservation.id)/pickup" `
				-Method Post -WebSession $studentSession `
				-Headers @{ 'X-CSRF-TOKEN' = (Get-CsrfToken $studentSession) }
		} -ExpectedStatus 403

		$staffSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		Sign-In $staffSession 'staff@celd.edu' $staffPassword

		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations" -Method Post `
				-WebSession $staffSession `
				-Headers @{ 'X-CSRF-TOKEN' = (Get-CsrfToken $staffSession) } `
				-ContentType 'application/json' -Body $reserveBody
		} -ExpectedStatus 403

		$pendingReservations = @(Invoke-RestMethod "$baseUrl/api/staff/reservations?status=Reserved" -WebSession $staffSession)
		if (-not ($pendingReservations | Where-Object { $_.id -eq $reservation.id })) {
			throw 'Staff status filtering did not include the Reserved record.'
		}
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/staff/reservations?status=unknown" -WebSession $staffSession
		} -ExpectedStatus 400

		$staffCsrfToken = Get-CsrfToken $staffSession
		$pickup = Invoke-RestMethod "$baseUrl/api/staff/reservations/$($reservation.id)/pickup" `
			-Method Post -WebSession $staffSession -Headers @{ 'X-CSRF-TOKEN' = $staffCsrfToken }
		if ($pickup.status -ne 'CheckedOut' -or $pickup.history.Count -ne 2) {
			throw 'Pickup state and history were not saved together.'
		}

		$staffCsrfToken = Get-CsrfToken $staffSession
		$returned = Invoke-RestMethod "$baseUrl/api/staff/reservations/$($reservation.id)/return" `
			-Method Post -WebSession $staffSession -Headers @{ 'X-CSRF-TOKEN' = $staffCsrfToken }
		if ($returned.status -ne 'Returned' -or $returned.history.Count -ne 3) {
			throw 'Return state and history were not saved together.'
		}
		$returnedItem = Invoke-RestMethod "$baseUrl/api/equipment/$equipmentItemId"
		if (-not $returnedItem.isAvailable) {
			throw 'The item remained unavailable after a successful return.'
		}

		$otherStudentSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		Sign-In $otherStudentSession 'student2@celd.edu' $secondStudentPassword
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations/mine/$($reservation.id)" -WebSession $otherStudentSession
		} -ExpectedStatus 404
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations/$($reservation.id)/cancel" -Method Post `
				-WebSession $otherStudentSession `
				-Headers @{ 'X-CSRF-TOKEN' = (Get-CsrfToken $otherStudentSession) }
		} -ExpectedStatus 404

		$restartReserveToken = Get-CsrfToken $studentSession
		$restartReservation = Invoke-RestMethod "$baseUrl/api/reservations" `
			-Method Post -WebSession $studentSession `
			-Headers @{ 'X-CSRF-TOKEN' = $restartReserveToken } `
			-ContentType 'application/json' -Body $reserveBody
		if ($restartReservation.status -ne 'Reserved') {
			throw 'A returned item could not be reserved again.'
		}

		$otherStudentToken = Get-CsrfToken $otherStudentSession
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations" -Method Post `
				-WebSession $otherStudentSession `
				-Headers @{ 'X-CSRF-TOKEN' = $otherStudentToken } `
				-ContentType 'application/json' -Body $reserveBody
		} -ExpectedStatus 409

		$cancelToken = Get-CsrfToken $studentSession
		$cancelled = Invoke-RestMethod "$baseUrl/api/reservations/$($restartReservation.id)/cancel" `
			-Method Post -WebSession $studentSession -Headers @{ 'X-CSRF-TOKEN' = $cancelToken }
		if ($cancelled.status -ne 'Cancelled' -or $cancelled.history.Count -ne 2) {
			throw 'Cancellation state and history were not saved together.'
		}
		$cancelledItem = Invoke-RestMethod "$baseUrl/api/equipment/$equipmentItemId"
		if (-not $cancelledItem.isAvailable) {
			throw 'The item remained unavailable after a successful cancellation.'
		}

		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/staff/reservations/$($reservation.id)/return" `
				-Method Post -WebSession $staffSession `
				-Headers @{ 'X-CSRF-TOKEN' = (Get-CsrfToken $staffSession) }
		} -ExpectedStatus 409
		$unchangedReservation = Invoke-RestMethod "$baseUrl/api/staff/reservations/$($reservation.id)" `
			-WebSession $staffSession
		if ($unchangedReservation.status -ne 'Returned' -or $unchangedReservation.history.Count -ne 3) {
			throw 'A rejected repeated return changed state or created another history event.'
		}

		$concurrentItemId = [int](@(Invoke-RestMethod "$baseUrl/api/equipment" |
			Where-Object { $_.isAvailable } | ForEach-Object { $_.id })[0])
		$concurrentToken1 = Get-CsrfToken $studentSession
		$concurrentToken2 = Get-CsrfToken $otherStudentSession
		$requestBody = @{ equipmentItemId = $concurrentItemId } | ConvertTo-Json
		Add-Type -AssemblyName System.Net.Http
		$handler1 = [System.Net.Http.HttpClientHandler]::new()
		$handler1.CookieContainer = $studentSession.Cookies
		$client1 = [System.Net.Http.HttpClient]::new($handler1)
		$request1 = [System.Net.Http.HttpRequestMessage]::new(
			[System.Net.Http.HttpMethod]::Post,
			"$baseUrl/api/reservations")
		$request1.Headers.Add('X-CSRF-TOKEN', $concurrentToken1)
		$request1.Content = [System.Net.Http.StringContent]::new(
			$requestBody,
			[System.Text.Encoding]::UTF8,
			'application/json')

		$handler2 = [System.Net.Http.HttpClientHandler]::new()
		$handler2.CookieContainer = $otherStudentSession.Cookies
		$client2 = [System.Net.Http.HttpClient]::new($handler2)
		$request2 = [System.Net.Http.HttpRequestMessage]::new(
			[System.Net.Http.HttpMethod]::Post,
			"$baseUrl/api/reservations")
		$request2.Headers.Add('X-CSRF-TOKEN', $concurrentToken2)
		$request2.Content = [System.Net.Http.StringContent]::new(
			$requestBody,
			[System.Text.Encoding]::UTF8,
			'application/json')

		$task1 = $client1.SendAsync($request1)
		$task2 = $client2.SendAsync($request2)
		$response1 = $task1.GetAwaiter().GetResult()
		$response2 = $task2.GetAwaiter().GetResult()
		$results = @([int]$response1.StatusCode, [int]$response2.StatusCode)
		$response1.Dispose()
		$response2.Dispose()
		$request1.Dispose()
		$request2.Dispose()
		$client1.Dispose()
		$client2.Dispose()

		$successCount = @($results | Where-Object { $_ -eq 201 }).Count
		$conflictCount = @($results | Where-Object { $_ -eq 409 }).Count
		if ($successCount -ne 1 -or $conflictCount -ne 1) {
			throw "Expected one concurrent reservation success and one controlled conflict; received: $($results -join ', ')."
		}

		$signOutToken = Get-CsrfToken $studentSession
		Invoke-RestMethod "$baseUrl/api/auth/sign-out" -Method Post `
			-WebSession $studentSession -Headers @{ 'X-CSRF-TOKEN' = $signOutToken } | Out-Null
		Assert-Status -Request {
			Invoke-RestMethod "$baseUrl/api/reservations/mine" -WebSession $studentSession
		} -ExpectedStatus 401

		Stop-Process -Id $server.Id -Force
		$server.WaitForExit(10000) | Out-Null

		$restartStdoutLog = Join-Path ([System.IO.Path]::GetTempPath()) "celd-smoke-$PID-restart.stdout.log"
		$restartStderrLog = Join-Path ([System.IO.Path]::GetTempPath()) "celd-smoke-$PID-restart.stderr.log"
		Remove-Item $restartStdoutLog, $restartStderrLog -ErrorAction SilentlyContinue
		$server = Start-Process -FilePath dotnet `
			-ArgumentList @("bin/$Configuration/net10.0/CELD.dll", '--urls', $baseUrl) `
			-PassThru -NoNewWindow `
			-RedirectStandardOutput $restartStdoutLog `
			-RedirectStandardError $restartStderrLog
		$ready = $false
		$lastHealthError = $null
		for ($attempt = 0; $attempt -lt 500 -and -not $ready; $attempt++) {
			if ($server.HasExited) { break }
			try {
				Invoke-RestMethod "$baseUrl/api/health" -TimeoutSec 1 | Out-Null
				$ready = $true
			}
			catch {
				$lastHealthError = $_.Exception.Message
				Start-Sleep -Milliseconds 200
			}
		}
		if (-not $ready) {
			$stdout = if (Test-Path $restartStdoutLog) { Get-Content $restartStdoutLog -Raw } else { '(no stdout captured)' }
			$stderr = if (Test-Path $restartStderrLog) { Get-Content $restartStderrLog -Raw } else { '(no stderr captured)' }
			$exitDetails = if ($server.HasExited) { "Process exit code: $($server.ExitCode)." } else { 'Process remained running but health endpoint did not become ready.' }
			throw "The CELD API did not restart against its existing database. $exitDetails`nLast health-check error: $lastHealthError`n--- STDOUT ---`n$stdout`n--- STDERR ---`n$stderr"
		}

		$restartedStaffSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
		Sign-In $restartedStaffSession 'staff@celd.edu' $staffPassword
		$persistedReturn = Invoke-RestMethod "$baseUrl/api/staff/reservations/$($reservation.id)" `
			-WebSession $restartedStaffSession
		if ($persistedReturn.status -ne 'Returned' -or $persistedReturn.history.Count -ne 3) {
			throw "Reservation $($reservation.id) and history were not retained across an application restart."
		}

		Write-Output "PASS: CSRF rejection, sign-in/out, role and ownership checks, concurrent reservation status $($results -join ', '), cancellation, pickup, return, and SQLite restart persistence."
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
	$env:Logging__LogLevel__Microsoft = $previousMicrosoftLogLevel
	$env:ConnectionStrings__CeldDatabase = $previousConnection
	$env:CELD_SEED_STUDENT_PASSWORD = $previousStudentPassword
	$env:CELD_SEED_STUDENT2_PASSWORD = $previousSecondStudentPassword
	$env:CELD_SEED_STAFF_PASSWORD = $previousStaffPassword
	Remove-Item $temporaryDatabase, "$temporaryDatabase-shm", "$temporaryDatabase-wal" -ErrorAction SilentlyContinue
	Remove-Item $serverStdoutLog, $serverStderrLog, $restartStdoutLog, $restartStderrLog -ErrorAction SilentlyContinue
}
