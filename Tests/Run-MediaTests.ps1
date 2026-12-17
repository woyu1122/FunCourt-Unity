$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $PSScriptRoot '../Assets/FunCourt/Scripts/MediaRules.cs'),(Join-Path $PSScriptRoot 'MediaTests.cs')
[MediaTests]::Run()
