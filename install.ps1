param([switch]$StageOnly, [string]$LightCraftExe = "$env:LOCALAPPDATA\Programs\ArtCraft\LightCraft\lightcraft.exe")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$service = Join-Path $env:LOCALAPPDATA 'Logi\LogiPluginService'
$target = Join-Path $service 'Applications\Loupedeck20\lightcraft'
$plugin = Join-Path $service 'Plugins\LightCraftCT'
if (!$StageOnly) {
    if (!(Test-Path -LiteralPath $LightCraftExe -PathType Leaf)) { throw 'Set -LightCraftExe to the installed lightcraft.exe.' }
    if (!(Test-Path "$service\Applications\Loupedeck20")) { throw 'Open Loupedeck with your CT first.' }
    if ((Test-Path $target) -or (Test-Path $plugin)) { throw 'Existing LightCraft files found. Back them up and remove the previous installation first.' }
}
$stage = Join-Path $env:TEMP ("LightCraftCT-" + [guid]::NewGuid())
$pack = "$stage\LightCraftCT"
$profile = "$stage\lightcraft"
New-Item -ItemType Directory -Path "$pack\bin","$pack\metadata","$pack\licenses",$profile | Out-Null
Copy-Item "$PSScriptRoot\bin\LightCraftCTPlugin.dll","$PSScriptRoot\bin\LightCraftCTPlugin.deps.json" "$pack\bin"
Copy-Item "$PSScriptRoot\LoupedeckPackage.yaml","$PSScriptRoot\Icon256x256.png" "$pack\metadata"
Copy-Item "$PSScriptRoot\Lucide-LICENSE.txt" "$pack\licenses"
[IO.Compression.ZipFile]::ExtractToDirectory("$PSScriptRoot\LightCraft-CT.LP4",$profile)
$id = (Get-Content "$profile\ApplicationInfo.json" -Raw | ConvertFrom-Json).defaultProfileName
if ($id -notmatch '^[A-F0-9]{32}$') { throw 'Unexpected profile id' }
$p = "$profile\Profiles\$id"
New-Item -ItemType Directory -Path "$p\metadata","$p\ActionColors" | Out-Null
Move-Item "$profile\ProfileInfo.json","$profile\ApplicationIcon.png","$profile\ActionIcons" $p
"type: Profile5`nname: $id`ndisplayName: LightCraft CT`nversion: 1.1.0" | Set-Content "$p\metadata\LoupedeckPackage.yaml" -Encoding ASCII
'{"additionalPluginNames":["LightCraftCT"]}' | Set-Content "$p\metadata\AdvancedInfo.json" -Encoding ASCII
'{"buttonPages":[],"encoderPages":[]}' | Set-Content "$p\metadata\ProfilePreview.json" -Encoding ASCII
if ($StageOnly) { Write-Output $stage; return }
Copy-Item $pack $plugin -Recurse
Copy-Item $profile $target -Recurse
$ws = New-Object -ComObject WScript.Shell
foreach ($folder in @([Environment]::GetFolderPath('Programs'),[Environment]::GetFolderPath('DesktopDirectory'))) {
    $link = Join-Path $folder 'LightCraft + Loupedeck.lnk'
    if (Test-Path $link) { continue }
    $ln = $ws.CreateShortcut($link)
    $ln.TargetPath = $LightCraftExe
    $ln.WorkingDirectory = Split-Path $LightCraftExe
    $ln.Arguments = '--control 49781'
    $ln.Description = 'LightCraft CT (localhost 49781)'
    $ln.Save()
}
Write-Output 'Restart Loupedeck, approve LightCraft CT in Add-on Manager and open LightCraft + Loupedeck.'
