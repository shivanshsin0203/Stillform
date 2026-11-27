# Stillform

Stillform is a portable desktop studio for Windows 11 x64. Preview a 4K wallpaper, choose a clock and taskbar layout, and apply the scene to your primary display. The public Jupiter edition includes the full Windows studio and NASA’s *Jupiter in Rotation* in still and live formats.

**[Download from the latest release](https://github.com/shivanshsin0203/Stillform/releases/latest)** · **[Visit the Stillform website](https://stillform-desktop-studio.readycedar131.chatgpt.site)**

![Stillform showing Jupiter in Rotation and its appearance controls](docs/studio.jpg)

## Run on Windows

1. Open the latest release above. Under **Assets**, choose **Stillform-Windows-x64.exe**. The **Source code** archives are for building the app yourself.
2. Run the executable on Windows 11 x64. The first launch extracts its bundled wallpaper and credits under `%LOCALAPPDATA%\Stillform\Starter\jupiter-v1`. No separate theme download or administrator account is required.
3. Select **Still** or **Live**, preview the clock, then choose **Apply to desktop**.
4. Open the Stillform icon near the Windows clock to edit your active desktop or choose **Restore desktop**. If you hide the notification area, open the executable again. **Quit** restores your previous desktop appearance and exits.

The executable is unsigned. Each release includes a SHA-256 checksum. To check a download in PowerShell, run `Get-FileHash .\Stillform-Windows-x64.exe -Algorithm SHA256` and compare the result with the release.

## Desktop controls

- **Wallpaper** — The included still and video are both 3840 × 2160. The studio fits the original scene to your display and mutes video playback.
- **Clock** — Use Centered weekday, Left clock, or Off. Choose Classic, Cinzel Decorative, Lobster, or Audiowide.
- **Taskbar** — Choose Windows default or Rounded groups. Rounded groups has separate switches for the weather widget and the entire date, battery, and notification area. The full Windows taskbar returns when an app covers the desktop.
- **Desktop icons** — Hide icons while a theme is active and restore their previous visibility when you finish.
- **Playback** — Live mode falls back to the still on battery, under a maximized or fullscreen app, and during lock or suspend. Still mode uses the single image. Memory use varies with display size, video decoding, and whether the studio is open.

## Measured memory use

| Jupiter wallpaper mode | Private working set |
| --- | ---: |
| Still | 199–201 MiB |
| Live | 766–837 MiB |

These are six readings taken 5–30 seconds into each mode on one Windows 11 build 26200 machine. An isolated benchmark loaded the release with the studio hidden, the 3840 × 2160 Jupiter asset, and a 1920 × 1080 output. The readings cover the process's private working set. Graphics memory, Explorer, and the optional taskbar helper are outside that measurement. Hardware, display size, decoding, and studio previews affect the result.

## Build from source

On Windows x64 with .NET Framework 4.8, clone the repository or extract its source archive. From the repository root in PowerShell, run:

```powershell
.\build.ps1
.\Stillform.exe
```

The build script uses the .NET Framework C# compiler and WPF libraries installed with Windows. It embeds the resources in `payload/` and the app artwork, fonts, and compiled video shader from `src/`. A built copy runs offline. Windows N editions may require the Media Feature Pack for live video.

To run the built-in verification against an isolated window, use:

```powershell
$result = Start-Process .\Stillform.exe -ArgumentList '--verify' -Wait -PassThru
$result.ExitCode
```

A successful check exits with code 0. It exercises the studio, gallery, taskbar options, and a test wallpaper host without applying a theme to Explorer.

## How the app works

The C# and WPF studio previews and applies a temporary wallpaper layer behind the primary display’s icons. The taskbar helper measures Explorer’s current controls and restores their original shape when the app closes. If Explorer restarts or you change monitors, reopen the studio and apply the theme again.

## Credits

Jupiter imagery is credited to NASA’s Goddard Space Flight Center and the Space Telescope Science Institute. [Original NASA visualization](https://svs.gsfc.nasa.gov/12021/)

The three bundled display fonts include their SIL Open Font License notices. [Media and font notices](payload/notices/)
