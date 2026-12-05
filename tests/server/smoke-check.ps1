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
			-ArgumentList @("bin/$Configuration/net9.0/CELD.dll", '--urls', $baseUrl) `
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
