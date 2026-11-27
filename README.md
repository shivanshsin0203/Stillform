<img src="src/brand/stillform-header.png" alt="Stillform" width="72">

# Stillform

A Windows desktop studio for 4K still and live wallpapers, custom clocks, and rounded taskbar groups.

![Windows 11](https://img.shields.io/badge/Windows-11-2761a4) ![x64](https://img.shields.io/badge/architecture-x64-555566) ![.NET Framework 4.8](https://img.shields.io/badge/.NET_Framework-4.8-5634a6) ![App license unspecified](https://img.shields.io/badge/app_license-unspecified-655f65) [![Latest release](https://img.shields.io/github/v/release/shivanshsin0203/Stillform)](https://github.com/shivanshsin0203/Stillform/releases/latest) [![Release downloads](https://img.shields.io/github/downloads/shivanshsin0203/Stillform/total)](https://github.com/shivanshsin0203/Stillform/releases)

**[Download for Windows](https://github.com/shivanshsin0203/Stillform/releases/download/v4.1.0/Stillform-Windows-x64.exe)** · **[GitHub release](https://github.com/shivanshsin0203/Stillform/releases/latest)** · **[Explore the website](https://shivanshsin0203.github.io/Stillform/)** · **[Wallpaper credits](CREDITS.md)**

![Stillform’s native studio showing Jupiter with clock, playback, icon and taskbar controls](docs/assets/build4-studio.jpg)

## Download and run

Open **Stillform-Windows-x64.exe** and choose **Download full library**. Jupiter is available immediately. Stillform downloads the other 48 wallpapers directly from MotionBGs, including their still images and live videos (about 1.5 GB total). After installation, all 49 work offline. You can stop the download and resume by quitting and reopening Stillform. Completed wallpapers stay installed.

If you are upgrading, quit the previous version from its tray icon before opening the new file. No manual extraction or folder setup is required. The [older editable ZIP](https://github.com/shivanshsin0203/Stillform/releases/tag/v4.0.0) includes only Jupiter. [Wallpaper credits](CREDITS.md)

| Download | Size | SHA-256 |
| --- | ---: | --- |
| One-file executable | 15.1 MiB | `093d3d72fa7162a12d93b307237b8db5b5ecd3f96401dfc4d509cfa985d57a96` |
| Legacy v4.0 editable ZIP | 14.54 MiB | `eabf772e54c5bc629e6dadd6649d51b726fd4fde91a49cb9e6b49226aaf96259` |

This executable is unsigned, so Windows SmartScreen may show an unknown-publisher warning. The release checksum lets you check that the file matches the published download. [How SmartScreen assesses downloads](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation)

## System requirements

Windows 11 x64, .NET Framework 4.8, and room for the downloaded file and its unpacked assets. Windows 11 includes .NET Framework 4.8 or later. A GPU with hardware video decoding is recommended for 4K Live. Windows N editions can require Microsoft’s Media Feature Pack.

## Features

- **Wallpaper studio.** Search and filter the collection, preview Still or Live, or expand the preview. The gallery shows source resolution and the primary display’s current pixel dimensions.
- **Desktop clock.** Centered weekday sets weekday, date and local time at the top. Left clock puts the weekday above the time and date. Choose Classic, Cinzel Decorative, Lobster, or Audiowide. Choose Off for clean artwork.
- **Rounded taskbar.** Set weather and the whole date, battery and notification area independently. A maximized app gets the full Windows bar. Windows default hands the bar back to Windows. The rounded style respects the system’s visibility preference.
- **Desktop icons.** Temporarily hide the icon view across monitors. Desktop files and their positions are preserved.
- **Tray controls.** **Edit this desktop** recalls the applied wallpaper and its settings. **Browse wallpapers**, **Restore desktop**, and **Quit** are available from the same panel.
- **Battery-aware playback.** Live falls back to the matching still on battery, under a maximized or fullscreen app on the primary display, and during lock or suspend. Hidden and minimized studios stop their own preview.

## Quick start

1. Choose **All wallpapers** or a collection. Click a thumbnail to bring it into the **Desktop studio**.
2. In **Appearance**, choose your mode, taskbar style, icon visibility, clock position and font. On a narrow window, the **Appearance** shortcut jumps to these controls.
3. Choose **Apply to desktop**. The studio hides and the primary monitor shows the selected scene. Open the icon near the clock, or launch the executable again to change it.
4. **Restore desktop** brings back the underlying Windows wallpaper and shell settings. **Quit** restores them and exits.

| Wallpaper gallery | Applied wallpaper layer | Notification-area panel |
| --- | --- | --- |
| ![Jupiter in the gallery](docs/assets/build4-gallery.jpg) | ![Jupiter and the desktop clock from the native wallpaper renderer](docs/assets/build4-desktop.jpg) | ![Active Jupiter theme and controls in the tray panel](docs/assets/build4-tray.jpg) |

Images were captured from the public Jupiter release. The applied view uses Stillform’s real wallpaper renderer in an isolated display host.

### Keyboard shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+F | Open wallpaper search |
| Arrow keys, then Enter | Select and open a gallery tile |
| Esc | Leave the expanded preview, return from the gallery, or dismiss the tray panel |

## Resource usage

<!-- resource-benchmark-start -->
| Render target | Wallpaper | Studio | RAM (MiB) | CPU | GPU engine |
| --- | --- | --- | ---: | ---: | ---: |
| 1920 × 1080 | Still | Hidden | 205.0 | 0.01% | 0.00% |
| 1920 × 1080 | Still | Open | 203.8 | 0.03% | 0.00% |
| 1920 × 1080 | Live | Hidden | 794.4 | 1.61% | 26.64% |
| 1920 × 1080 | Live | Open | 1139.5 | 3.32% | 35.81% |
| 3840 × 2160 | Still | Hidden | 330.4 | 0.01% | 0.00% |
| 3840 × 2160 | Still | Open | 332.8 | 0.00% | 0.00% |
| 3840 × 2160 | Live | Hidden | 948.3 | 2.17% | 27.13% |
| 3840 × 2160 | Live | Open | 1332.8 | 2.05% | 34.22% |

These are measurements of Build 4 with the full 49-theme development catalog selecting Jupiter. Windows 11 build 26200 ran on a Core i5-13420H with Intel UHD Graphics and an RTX 4050 Laptop GPU. The physical panel was 1080p. Both display sizes were rendered in isolated offscreen windows. Open means the studio preview and desktop renderer were both running.

Each value averages nine roughly one-second performance-counter readings after warm-up. RAM is the process’s private working set. CPU is normalized across 12 logical processors. GPU is the busiest GPU engine attributed to that process. Rounded zero readings apply to this sample window. Explorer, the desktop compositor, the optional shell helper, physical display output, and startup costs were outside the measurement. Actual use will vary with your machine and selected wallpaper.
<!-- resource-benchmark-end -->

## How it works

```mermaid
flowchart LR
    A[Studio preview] -->|Apply| B[Wallpaper layer behind desktop icons]
    A --> C[Session helper]
    C --> D[Temporary taskbar region and icon visibility]
    B -->|Restore or Quit| E[Windows desktop]
    D -->|Restore or connection closes| E
```

The native C# and WPF studio center-crops the original artwork, then prepares the still at the display’s pixel dimensions. A 3840 × 2160 monitor gets the full UHD frame. A 1920 × 1080 display receives a downsampled image. The muted video uses the same framing. The clock updates once per minute.

The session helper checks that Explorer owns the shell windows, saves the original taskbar region, and uses Windows UI Automation to measure its buttons. It watches layout changes and restores the original shape and icon visibility when the studio’s connection closes, including after an unexpected exit. Windows manages its underlying wallpaper or slideshow throughout.

On first video playback, Stillform probes five known shades in the bundled playback-levels.mp4. If the decoder reports limited-range black and white, the app expands the range for the live preview and desktop. This check runs once per session. The source media retains its original resolution and colors.

## Customize

Put an authorized theme in `themes/<slug>/` with `still.png` or `still.jpg`, `thumb.jpg`, and `live.mp4`. Stillform prefers PNG when both still formats exist. All three types of asset are required. While the app is closed, you can replace the live clip with a higher-resolution copy of the same scene.

Add an entry to the **array** in `themes/catalog.json`. Use a unique ID made of letters, digits, or hyphens. Keep the actual dimensions, source title and creator credit accurate. Build 4’s source-link validator accepts HTTPS URLs on `motionbgs.com` and `svs.gsfc.nasa.gov`. An existing entry looks like this:

```json
{
  "Id": "jupiter",
  "Group": "Planets",
  "Title": "Jupiter in Rotation",
  "Description": "Hubble observations of Jupiter",
  "Credit": "NASA Goddard / Space Telescope Science Institute",
  "Page": "https://svs.gsfc.nasa.gov/12021/",
  "Width": 3840,
  "Height": 2160
}
```

Clock, font, icons, weather, and tray preferences are set in **Appearance**. Click **Apply to desktop** after editing them.

## Build from source

Clone or extract the repository on Windows x64. In PowerShell, from the project root, run:

```powershell
.\build.ps1
$result = Start-Process .\Stillform.exe -ArgumentList '--verify' -Wait -PassThru
$result.ExitCode
```

The build uses the Windows .NET Framework compiler and embeds the artwork, fonts, and shader. The catalog, wallpapers and calibration clip sit beside the app under `themes/`. The self-test checks every theme, clock and taskbar control, then exercises wallpaper attachment and restoration twice in invisible windows owned by Stillform. A successful check returns 0. Run **Stillform.exe** normally to open the studio.

To build the one-file edition from the public source, run `.\tools\build-portable.ps1`. The output is `bin\Stillform-Windows-x64.exe`.

## Safety, privacy and uninstall

Stillform runs as the current user. It installs no service, driver, or startup entry and sends no usage telemetry. Publisher links open in your browser when selected. To remove the single-file edition, choose **Quit**, then delete the executable and optionally its local data folder at `%LOCALAPPDATA%\Stillform\Starter\jupiter-v4`. For the ZIP edition, delete the extracted folder after quitting. Choose **Restore desktop** at any time to undo the shell changes.

## Troubleshooting

- **Explorer restarted or a monitor changed.** Reopen Stillform and apply the theme again. The wallpaper layer depends on Windows Explorer’s desktop window arrangement, which can change between Windows updates.
- **Live shows a still.** Check battery power, whether another app covers your desktop, and lock or suspend status. On a Windows N edition, check the Media Feature Pack. UHD live playback also depends on the graphics hardware and decoder.
- **Tray icon is hidden.** Open Stillform.exe again. Enable **Date, battery & tray** under Rounded groups, then apply.
- **Rounded groups looks like one strip.** If Windows supplies limited button geometry, Stillform uses rounded edges on a single strip. Windows manages an auto-hidden or vertical taskbar.
- **Startup reports missing media.** Extract the entire ZIP first. Keep `themes/catalog.json`, all three Jupiter media files, and the calibration clip in their original relative paths.

## Credits and licensing

NASA Goddard and the Space Telescope Science Institute produced the Jupiter imagery. The development library credits MotionBGs themes individually. Cinzel Decorative, Lobster and Audiowide are supplied with their SIL Open Font License notices in `src/fonts/`. The project has no declared public license for the application code at this time. [Full source and license credits](CREDITS.md)
