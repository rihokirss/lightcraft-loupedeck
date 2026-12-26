param([string]$Dotnet = 'dotnet')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName System.IO.Compression.FileSystem
& $Dotnet build LightCraft -c Release --nologo
if ($LASTEXITCODE) { throw 'Build failed' }
$out = Join-Path $PSScriptRoot 'dist'
$stage = Join-Path $out ("package-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path "$stage\bin" | Out-Null
Copy-Item LightCraft/bin/Release/net10.0/LightCraftCTPlugin.dll,LightCraft/bin/Release/net10.0/LightCraftCTPlugin.deps.json "$stage\bin"
Copy-Item LightCraft/LoupedeckPackage.yaml,LightCraft/Lucide-LICENSE.txt,install.ps1,README.md "$stage"
Copy-Item profile/ApplicationIcon.png "$stage\Icon256x256.png"
[IO.Compression.ZipFile]::CreateFromDirectory("$PSScriptRoot\profile","$stage\LightCraft-CT.LP4")
Copy-Item "$stage\LightCraft-CT.LP4" $out -Force
$test = & "$stage\install.ps1" -StageOnly
$info = Get-ChildItem "$test\lightcraft\Profiles\*\ProfileInfo.json" | Get-Content -Raw | ConvertFrom-Json
$mode = $info.layout.layoutModes[0]
if ($mode.encoderPages.Count -ne 2 -or $mode.touchPages[0].controls.Count -ne 12 -or
    $mode.wheelPages[0].templateName -ne 'LightCraftCT___WheelToolLightCraftZoom' -or
    (Get-ChildItem "$test\lightcraft\Profiles\*\ActionIcons\*.ict").Count -ne 14) { throw 'Incomplete profile' }
$name = 'LightCraft-CT-v1.1.0-Windows.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($stage,"$stage.zip")
Move-Item -LiteralPath "$stage.zip" -Destination "$out\$name" -Force
Get-FileHash "$out\$name","$out\LightCraft-CT.LP4" | ForEach-Object { $_.Hash.ToLowerInvariant() + '  ' + (Split-Path $_.Path -Leaf) } | Set-Content "$out\SHA256SUMS.txt" -Encoding ASCII
Get-Content "$out\SHA256SUMS.txt"
