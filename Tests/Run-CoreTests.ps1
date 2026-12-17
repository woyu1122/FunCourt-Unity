$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot '../Assets/FunCourt/Scripts/Core.cs'),(Join-Path $PSScriptRoot 'CoreTests.cs')
$testOutput = [FunCourtCoreTests]::Run()
Write-Output $testOutput
if ($testOutput -notmatch 'RESULT \d+ passed, 0 failed') { exit 1 }
