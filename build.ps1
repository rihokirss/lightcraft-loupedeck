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
$buttons = $info.layout.squarePage.controls
foreach ($mapping in @('1:undo','6:grid','9:edit','7:prev','10:next','11:0')) {
    $pos,$command = $mapping.Split(':')
    if ($buttons[[int]$pos].pressAction -notlike "*___$command") { throw "Wrong command at $pos" }
}
if ($buttons[1].fnPressAction -notlike '*___redo' -or $buttons[11].fnPressAction -notlike '*___unflag') { throw 'Incorrect Fn bindings' }
$export = $info.macroCommands | Where-Object { $buttons[4].pressAction -eq ('$@Generic___@Macro___' + $_.name) }
if ($export.actionEditorCommands[0].actionParameters.keyboardKey -notlike 'Shift+KeyE___*') { throw 'Export shortcut missing' }
$name = 'LightCraft-CT-v1.2.0-Windows.zip'
[IO.Compression.ZipFile]::CreateFromDirectory($stage,"$stage.zip")
Move-Item -LiteralPath "$stage.zip" -Destination "$out\$name" -Force
Get-FileHash "$out\$name","$out\LightCraft-CT.LP4" | ForEach-Object { $_.Hash.ToLowerInvariant() + '  ' + (Split-Path $_.Path -Leaf) } | Set-Content "$out\SHA256SUMS.txt" -Encoding ASCII
Get-Content "$out\SHA256SUMS.txt"
