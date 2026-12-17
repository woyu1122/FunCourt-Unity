$ErrorActionPreference='Stop'
Add-Type -Path @("$PSScriptRoot/../Assets/FunCourt/Scripts/DraftStorage.cs","$PSScriptRoot/DraftStorageTests.cs")
[DraftStorageTests]::Run()
