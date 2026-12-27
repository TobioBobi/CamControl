# CamControl

Windows app for PTZ cameras that support the HTTP-CGI command interface
`/cgi-bin/ptzctrl.cgi?ptzcmd&…`, regardless of manufacturer or model.

The WPF interface automatically switches between full, compact and minimal views
using the available client width and height in logical units. The default full
window is 636 × 468 including the Windows frame. Compact views keep clickable
held direction and zoom controls; minimal views keep all seven presets. Presets
form a two-column block, a horizontal strip or a vertical column. Shortcut numbers
remain visible beside single-line, ellipsized names; tooltips and accessible names
contain the full name. The ↗ button restores the last usable full size and position
within the current monitor work area. Small views omit settings, regular status
and the demo preview. Warnings and camera errors are shown only in full view;
use ↗ to expand the window and read them. Keyboard shortcuts remain available
in every view.

Layout changes stop held manual movement before reordering/hiding controls and
release capture. An idle resize sends no camera commands and never resizes the
outer window. Native resizing prevents dimensions that cannot fit all seven
minimal presets. Thresholds include hysteresis and use current font measurements.
Windows DPI scaling retains logical control sizes; unusually restricted work
areas allow scrolling. The demo never expands the window automatically.

In camera mode, the main window automatically remembers its normal size and
position, maximized state, and last usable full-view rectangle across restarts.
A minimized window restarts visibly. Saved bounds are fitted to the current
monitor work area; missing or damaged data uses the 636 × 468 default.
The data lives in `%LOCALAPPDATA%/CamControl/window-placement.json`.
Demo mode starts with the default window and never reads or writes camera window
data. Switching into demo first saves the camera rectangle; switching back restores it.
Other dialogs keep their existing behavior.

All settings, the preset editor, first-run setup and overwrite confirmation share
the same styles. Dark is the default; **Settings > Appearance** saves dark, light
or Windows appearance in `appearance.json`. Windows high contrast takes priority.

`CameraController` owns cancellation, independent movement/zoom inputs and
stop-before-preset/close sequencing. `CameraInput` connects WPF mouse capture
and keyboard events to it. `CamControlService` retains the HTTP protocol and
serialization. `CameraSession` preserves the existing settings formats and
keeps demo configuration separate. A highlighted preset means **last requested**,
not confirmed arrival at a physical position.

## Camera compatibility

Compatibility depends on the camera's supported commands, rather than a brand
or model list. The camera must accept HTTP GET requests at the endpoint above,
using IPv4, port 80, and no authentication. CamControl uses:

| Function | Commands and parameters |
| --- | --- |
| Pan/tilt | `up`, `down`, `left`, `right`, each with `&10&10` |
| Zoom | `zoomin`, `zoomout`, each with `&5` |
| Stop | `ptzstop&10&10`, `zoomstop&5`, `focusstop&5` |
| Presets | `poscall&N`, `posset&N`, with N = 1–6 or 9 |

For example, preset 1 is recalled with
`http://CAMERA-IP/cgi-bin/ptzctrl.cgi?ptzcmd&poscall&1`.
HTTP-CGI describes the interface style; another HTTP camera API does not
necessarily support this command set. Verify the commands against the camera's
documentation and actual hardware. Protocol references:
[HTTP-CGI requests](https://docs.ptzoptics.com/dev/guides/http-api-getting-started/),
[preset commands](https://docs.ptzoptics.com/dev/http-api/Movement/preset-commands-get-preset-command/).

Draft Store descriptions are available in [German](docs/store-listing.md),
[English](docs/store-listing.en.md) and [Spanish](docs/store-listing.es.md).

Settings > Info & Datenschutz shows the build version, publisher TobioBobi,
project/support link and privacy information. The app embeds the same
privacy text maintained in this repository in [German](docs/privacy.md),
[English](docs/privacy.en.md), [Spanish](docs/privacy.es.md), [Italian](docs/privacy.it.md) and [Russian](docs/privacy.ru.md). The GitHub link
opens the browser only when clicked. A public privacy URL for the Store listing
will be configured when preparing the Store submission.

## Languages

CamControl supports German, English, Spanish, Italian and Russian, including first-run setup, settings,
help, privacy information, demo labels and accessible control names. The default
follows the Windows display language: German, Spanish, Italian and Russian regional variants use
their respective translations; other languages use English.
**Settings > Language / Sprache** offers the Windows setting, Deutsch, English,
Español, Italiano and Русский. Save the choice and close/reopen the app to apply it.
The preference is stored in `%LOCALAPPDATA%/CamControl/language.json` separately
from camera settings. Changing languages preserves custom preset names and does
not change regional number/date formats or the camera protocol.

Translations use `CamControl/Resources/Strings.resx` (complete English fallback)
with `Strings.de.resx`, `Strings.es.resx`, `Strings.it.resx` and `Strings.ru.resx`. Both C# and XAML use the shared `Texts` accessors. See
[localization.md](docs/localization.md) for adding a language and validation.

## Development

Developing CamControl from source requires the .NET 10 SDK. Use Windows to run
the WPF app and its UI checks. For Visual Studio development, use Visual Studio
2026 with the .NET desktop development workload.
`global.json` selects a stable .NET 10 SDK and allows newer .NET 10 feature bands.

```powershell
dotnet build CamControl.sln -c Release
dotnet run --project Tests/SettingsCheck/SettingsCheck.csproj -c Release
dotnet run --project Tests/CameraUiCheck/CameraUiCheck.csproj -c Release
```

The checks use fake HTTP handlers and do not contact a real camera. WPF checks
create offscreen windows and briefly open local modal dialogs. They render
previews into `artifacts/ui-preview`. See [the settings and service tests](Tests/SettingsCheck/README.md)
and [the UI tests](Tests/CameraUiCheck/README.md) for coverage.

Changes follow `feature/*` or `fix/*` → `develop` → `master`. Start work from
`develop` and target feature/fix pull requests at `develop`. Follow the linked
branch workflow for review and pull request creation. Prepare the shared
release version, manifest, changelog and release notes in those branches. Features
in the same release use the same target version. CI checks release preparation
before merging; merging the tested batch into `master` is the only publication
step. See [the branch and release workflow](docs/branch-workflow.md).

GitHub Actions builds Debug and Release on Windows with .NET 10 and runs both
check programs on each push or pull request to `develop` or `master`. The workflow can also
be started manually. It also builds an unsigned self-contained x64 MSIX test
package and uploads it as an artifact. See [MSIX build and installation](docs/msix.md)
for local test signing and preparation of a Store package.

For local camera simulation, run CamDummy and start CamControl with
`--camdummy` in another terminal:

```powershell
dotnet run --project CamDummy/CamDummy.csproj
dotnet run --project CamControl/CamControl.csproj -- --camdummy
```

CamControl connects directly to CamDummy on `http://localhost:8080/` and keeps
the test settings in `%LOCALAPPDATA%\CamControl\CamDummy`. Choose the start and
end presets in CamControl's automatic positions settings. Keep CamDummy open
when opening and closing CamControl to see the presets recalled in the panorama.
The flag works in Debug and Release. A plain Debug start also opens CamDummy
mode. A plain Release start uses the normal camera configuration and can move
the configured camera on startup or shutdown.

### Codex Cloud

Start from the current `origin/develop` checkout and follow
[`AGENTS.md`](AGENTS.md). The release checks in the
[branch workflow](docs/branch-workflow.md) use Python and Git. The settings
and service check targets standard .NET 10 and needs UDP loopback for its ONVIF
test. Use the existing GitHub Actions Windows workflow for the solution build,
WPF checks and MSIX packaging. Interactive WPF checks and real-camera testing
use a Windows machine, with access to the camera network for hardware checks.

## Running a build

Without a saved camera address, startup offers camera setup or an integrated
demo. To try the demo regardless of existing settings, start the Release build
with `--demo`, or choose Settings > Demo-Modus > Demo starten. The demo is only
active for that session and preserves the saved camera IP. Its internal HTTP
handler cannot send network requests. Both camera control modes share the
command and lifecycle logic.

The demo displays a schematic stage, the camera frame and a cropped preview.
Presets, held movement/zoom buttons and keyboard controls update the simulation.
This is not live video. The camera's real protocol still needs hardware testing.
See [the certification test instructions](docs/store-testing.md).

```powershell
dotnet run --project CamControl/CamControl.csproj -c Release -- --demo
```

In **Settings** > **Camera**, choose **Search for a camera on the network**.
CamControl selects a single result automatically. If several cameras appear,
choose one. Select **Save** to apply the selection. If a camera is already
configured, choose **Change camera** to open setup. Enable ONVIF on the camera
and connect it to the same local network. Discovery uses IPv4 multicast and
the camera's ONVIF device ID. Control still uses HTTP-CGI on port 80.
[ONVIF Core Specification](https://www.onvif.org/specs/core/ONVIF-Core-Specification.pdf)

CamControl rediscovers the saved device before issuing startup commands and
after a connection failure. When the device is unavailable, CamControl keeps
looking in the background. A configured startup preset waits for the first
successful recognition. After a connection failure, CamControl stops motion
on the rediscovered camera before restoring the controls. Failed movement
and preset commands are never replayed.

Choose **Enter IP address** to set a fixed IPv4 address. When changing a camera,
the field starts with its saved IP address. **Save** applies the selected camera
or the manually entered address. Closing the dialog discards unsaved edits.
Opening settings cancels pending camera commands and attempts all stops first.
The "Hilfe & Voraussetzungen" page explains network and runtime requirements,
current camera compatibility limits, setup, preset numbers, keyboard/mouse
controls, optional startup/exit presets and troubleshooting. Compatibility of
the command set, including preset saving, must be tested on actual hardware.

Settings > **Buttons & Presets** lists all seven position buttons. **Bearbeiten …**
opens a separate editor with held direction/zoom controls, preset recall, and
confirmed position saving using `ptzcmd&posset&N`. Names are saved independently
in `%LOCALAPPDATA%/CamControl/buttons.json`; renaming sends no preset-save command.
Keyboard shortcuts 1–6 and 9 remain fixed; all seven camera preset numbers and positions are editable.
The camera stores physical positions. Demo names and saved positions stay in
memory for the session and do not change the real configuration. Closing an
editor discards an unsaved name, but does not undo camera motion or saved presets.
The save command must be supported by the camera's HTTP-CGI interface. A
successful HTTP response is not independent readback of the stored position.

Manual movement and zoom stop on key/mouse release, loss of mouse capture,
window deactivation, settings opening and application closing. Pending commands
are cancelled before the lifecycle stop commands are sent.
Camera controls are disabled during a preset sequence or while stopping.
Closing calls the selected exit preset only after all stop commands succeed.
Network failures can prevent the camera from receiving or confirming a stop;
an unconfirmed stop is shown as an error in full view.

Framework-dependent builds require the .NET 10 Desktop Runtime on the target
Windows PC. MSIX packages include the .NET runtime.

Automatic startup and exit presets are configured in **Einstellungen >
Automatische Positionen** and applied with **Automatik speichern**. Save becomes
enabled only when a selection differs from its saved value. Each selection
allows None or one of the seven buttons. Without saved choices, startup and exit
perform no preset motion. Choices persist in `automatic-positions.json`. Demo choices remain in
memory for the session. Preset 9 is ordinary: no timed focus sequence or loading
animation remains. HTTP completion does not confirm arrival at the physical target.

### Per-user camera preset numbers

Each button has a configurable camera preset number, independent of its keyboard
shortcut. In the preset editor, save the name and number with **Zuordnung speichern**;
then save or recall the camera position. Changing the assignment sends no camera
command and does not copy or delete the old camera preset. Saving a position also applies the edited name and number after confirmation.
Recalling a position requires the number assignment to be saved first.

Names and assignments are stored together in the current Windows account's
`buttons.json`. Existing name-only files retain their original preset numbers.
Duplicate assignments in one account are rejected. Users of the same camera can
agree on separate ranges, for example 10-19, 20-29 and 30-39. Allowed numbers are
0-89 and 100-254, subject to camera support; 90-99 are excluded because some cameras
use them for special commands. Other accounts and camera control tools are not
blocked from overwriting these presets. Demo assignments remain in memory.
