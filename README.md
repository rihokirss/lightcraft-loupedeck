# LightCraft for Loupedeck CT

Edit photos in [LightCraft](https://github.com/storytold/lightcraft) with six physical dials, a touch screen and a live zoom wheel. This independent Windows plugin and profile were developed with LightCraft 0.24.0 and Loupedeck 6.4.1 on a Loupedeck CT.

**[Download the Windows package](https://github.com/rihokirss/lightcraft-loupedeck/releases/latest/download/LightCraft-CT-v1.2.0-Windows.zip)** · [Releases and checksums](https://github.com/rihokirss/lightcraft-loupedeck/releases)

![Zoom wheel at Fit, 44.4%, 100% and 1600%](docs/zoom-preview.png)

Turn the wheel to zoom in or out. Touch its face to fit the entire photo. The gauge reads the zoom from LightCraft, so it also follows changes made outside the controller. Each interval represents a doubling of magnification.

## Install on Windows

1. Install LightCraft and Loupedeck, connect the CT and open the Loupedeck configuration app once. Export any profiles you want to keep. Close LightCraft and exit Loupedeck before installation.
2. Extract the **Windows package** from Releases. It includes the plugin, the LP4 profile and the installer. The separate LP4 download only contains the layout.
3. Review the script. From PowerShell in the extracted folder, run `.\install.ps1`. For a custom location use `.\install.ps1 -LightCraftExe 'D:\Apps\LightCraft\lightcraft.exe'`. The installer refuses to overwrite an existing LightCraft profile or plugin. Use `.\install.ps1 -StageOnly` to prepare a temporary copy without installing.
4. Restart Loupedeck. Open the sliders icon in the right sidebar, then the gear, **Plugins → LightCraft CT**. This community plugin is unsigned. If you trust the code, select **Approve and load**. Updates can require approval again.
5. Turn on **Adapt to App**. Launch **LightCraft + Loupedeck** from the desktop or Start menu. Open a photo in Edit and bring the LightCraft window to the foreground.

![LightCraft CT in the Loupedeck Add-on Manager after approval](docs/plugin-ready.png)

**Local control access.** The added shortcuts start LightCraft with `--control 49781`. Its [control server](https://github.com/storytold/lightcraft/blob/v0.24.0/docs/control-protocol.md) listens on `127.0.0.1:49781`. Other local processes can issue commands to the app while it is running. Use this on a trusted machine. Closing LightCraft stops the listener. The original shortcut stays unchanged.

## Dial pages

Swipe vertically on either narrow strip to switch all six dials. Press a dial to reset just its current parameter. The left two columns below show Light. The right two show white balance and the parametric tone curve.

![Dial labels for both pages](docs/dial-preview.png)

| Position | Light | WB & Curves |
| --- | --- | --- |
| Top left / right | Exposure / Contrast | Temperature / Tint |
| Middle left / right | Highlights / Shadows | Curve Highlights / Curve Shadows |
| Bottom left / right | Whites / Blacks | Curve Lights / Curve Darks |

## Touch screen

![Twelve touch controls](docs/preview.png)

- **Prev Edit** applies the previous photo’s settings. **Clipping** toggles the clipping overlay. These two buttons send Ctrl+Alt+V and J. Keep the Edit canvas active and leave text fields before using them.
- **Before/After** compares versions. **Original** toggles the original view.
- **Auto WB** adjusts white balance. **Auto** runs automatic development. **Copy Edit** and **Paste Edit** transfer settings between photos.
- **Crop** opens the crop tool. **Pick** and **Reject** set flags. To reset the active photo, hold **Reset** for one second and release. Test this on a spare photo first.

## Physical buttons

| Button | Action |
| --- | --- |
| Undo / Fn + Undo | Undo / Redo |
| Save | Open the Export dialog (Shift+E) |
| A / B | Square Grid / Detail with the Edit panel open |
| C / D | Previous / Next photo |
| 1–5 | Set a star rating |
| E | Clear stars and keep the flag |
| Fn + E | Clear the flag and keep the stars |

Press **A**, select a photo with **C** or **D**, then press **B**. The selected photo opens with the Edit panel visible even if you previously closed the panel. Pressing **B** again leaves the panel open. **Save** opens the export dialog so you can review the output settings before writing a file.

## Upgrading from 1.1.0

Back up the profile and plugin folders listed below, including custom button colors. Exit Loupedeck, move the old folders outside the service directory, then install the complete 1.2.0 package. The new view commands require both the updated plugin and profile. Restore custom assignments selectively so the old layout does not replace the new arrow mappings.

## Troubleshooting and removal

If the wheel reads Offline, close all LightCraft windows and reopen the special shortcut. Confirm the plugin shows Ready and that LightCraft is in front. Test the wheel and both dial pages on a sample photo. The previews above illustrate the artwork. Actual rendering depends on the device software.

To remove the integration, close both apps and back up your changes. Remove the LightCraft CT profile and plugin using Loupedeck, then remove the two added shortcuts. The installer uses only the following directories under `%LOCALAPPDATA%\Logi\LogiPluginService` for the installed profile and plugin.

- `Applications\Loupedeck20\lightcraft`
- `Plugins\LightCraftCT`

## Build

Use Windows, PowerShell, the .NET 10 SDK and the Loupedeck plugin API installed at `C:\Program Files\Logi\LogiPluginService\PluginApi.dll`. Run `.\build.ps1` from the repository root. This compiles the C# project, packs the editable files in `profile/` into an LP4, stages a test installation and writes a Windows ZIP and SHA-256 checksums to `dist/`. The proprietary SDK is not included.

Icons from [Lucide](https://lucide.dev/) 1.96.0. See the [icon license and credits](LightCraft/Lucide-LICENSE.txt).
