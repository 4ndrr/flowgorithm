# Flowgorithm

**Run [Flowgorithm](http://www.flowgorithm.org/) 4.5 on an Apple Silicon Mac. No Windows, Wine or Rosetta needed.**

[![Latest release](https://img.shields.io/github/v/release/4ndrr/flowgorithm?label=release)](https://github.com/4ndrr/flowgorithm/releases/latest)
![macOS 13+](https://img.shields.io/badge/macOS-13%2B-black)
![Apple Silicon](https://img.shields.io/badge/Apple%20Silicon-arm64-blue)
[![macOS compatibility tests](https://github.com/4ndrr/flowgorithm/actions/workflows/macos-tests.yml/badge.svg)](https://github.com/4ndrr/flowgorithm/actions/workflows/macos-tests.yml)

Flowgorithm is Devin Cook's free tool for learning to program with flowcharts. It is made for Windows. This project packages it as a standalone Mac app, compiled to native ARM64 code with [DAISY](https://github.com/nullmoth/daisy/releases/tag/v1.3) and .NET NativeAOT.

### [⬇ Download for Mac (DMG, 23 MB)](https://github.com/4ndrr/flowgorithm/releases/latest/download/Flowgorithm.dmg)

> [!NOTE]
> This is an unofficial, experimental and noncommercial build. It is not affiliated with or endorsed by Devin Cook or the DAISY project. See [Credits and licensing](#credits-and-licensing).

## Features

- Create, edit, run and save flowcharts in the original Flowgorithm editor
- Open `.fprg` files by double-clicking them in Finder
- Sharp text and charts on Retina displays
- Fast vertical and horizontal scrolling in large charts
- Native macOS Open and Save dialogs
- Switchable native macOS menu bar with the original in-window layout available
- Handles very large charts and exports them as lossless PNG images (see [Performance](#performance))
- Responsive pause, resume and stop controls during full-speed execution
- Native macOS print preview and PDF export, including multiple functions
- Improved Command-key shortcuts and keyboard layout handling

## What's new

- **Build 13 (latest): faster loading and lower memory use.** A 50,000-block chart opened in the real editor in about 25.5 seconds, down from 40.5 seconds, with 45% lower peak RSS. [Release notes](https://github.com/4ndrr/flowgorithm/releases/tag/v4.5.0-arm64.13)
- **Build 12: smoother scrolling in very large charts.** The app now only processes the part of the chart you can see, and updates the window faster on Retina displays. [Release notes](https://github.com/4ndrr/flowgorithm/releases/tag/v4.5.0-arm64.12)
- **Build 11: much faster scrolling.** The app no longer recalculates the whole chart at every scroll step. Scrolling also follows the size of your trackpad or wheel movement, in both directions. [Release notes](https://github.com/4ndrr/flowgorithm/releases/tag/v4.5.0-arm64.11)
- **Build 10: much faster PNG export.** In tests, a 1,000-block chart went from 43 to about 3 seconds, and very tall images now work. [Release notes](https://github.com/4ndrr/flowgorithm/releases/tag/v4.5.0-arm64.10)
- **Build 9: faster large charts.** Drawing large flowcharts and saving `.fprg` files is much quicker. [Release notes](https://github.com/4ndrr/flowgorithm/releases/tag/v4.5.0-arm64.9)

Build 13 includes everything from builds 9, 10, 11 and 12. See the [changelog](CHANGELOG.md) for older builds.

## Install

1. Download and open [Flowgorithm.dmg](https://github.com/4ndrr/flowgorithm/releases/latest/download/Flowgorithm.dmg).
2. Drag **Flowgorithm** onto the **Applications** folder.
3. Eject the disk image and open the app from Applications.

**Does macOS block the app?** It is not notarized by Apple, so Gatekeeper may stop it the first time. If you trust this release, follow Apple's guide to [open that one app](https://support.apple.com/en-us/102445). Leave the other macOS protections on.

**Try it out:** download [Somtest.fprg](Somtest.fprg), open it and click the green Run button. The console should show `15`.

<details>
<summary>Upgrading, ZIP download, checksums and setting the default app</summary>

- **Upgrading:** if you have an older build named Flowgorithm M1, close it and move the older app to a backup location. If another Flowgorithm.app is already installed, put this app in a separate folder inside Applications to preserve the existing installation.
- **ZIP:** the same app is available as a [ZIP file](https://github.com/4ndrr/flowgorithm/releases/latest/download/Flowgorithm.zip).
- **Checksum:** run the command below and compare the result with the `.sha256` file on the [release page](https://github.com/4ndrr/flowgorithm/releases/latest).

  ```bash
  shasum -a 256 Flowgorithm.dmg
  ```

- **Default app:** select an `.fprg` file in Finder, press Command-I and choose **Flowgorithm** under **Open with**. Click **Change All…** to use it for every `.fprg` file.

</details>

## Using the app

**Print or export a PDF:** choose **File → Print** (Command-P). Each function is fitted to its own page. Use the macOS print dialog to select pages or save them as a PDF.

**Switch menu layouts:** choose **Flowgorithm → Use macOS Menu Bar** or **Appearance → Use macOS Menu Bar**. The app switches immediately and remembers your preference.

**Keyboard shortcuts:**

| Shortcut | Action |
|---|---|
| Command-N | New |
| Command-O | Open |
| Command-S | Save |
| Command-P | Print |
| Command-Z | Undo |
| Command-Y | Redo |

Text fields support Command-A, C, X and V.

## Requirements

| | |
|---|---|
| **Mac** | Apple Silicon. Tested on an M1 with 8 GB RAM only; Intel Macs are not supported |
| **macOS** | Built for macOS 13 or later. Locally tested on macOS 27.3; see [automated macOS compatibility tests](https://github.com/4ndrr/flowgorithm/actions/workflows/macos-tests.yml) |
| **Disk space** | About 77 MB |

## Performance

Recent builds are much faster with large charts. These are the main results on a Mac M1 with 8 GB RAM. A block is one simple assignment in the flowchart.

| Test | Before | After |
|---|---:|---:|
| Document open, 100,000 blocks | 11.85 s (build 12) | **4.63 s** (build 13) |
| Peak memory, open and first viewport, 100,000 blocks | 1,667.8 MiB (build 12) | **658.8 MiB** (build 13) |
| Median render time per scroll step, 50,000 blocks | 3,082 ms (build 10) | **3 ms** (build 12) |
| Test run with full PNG export, 1,000 blocks | 43.01 s (build 9) | **3.14 s** (build 10) |
| Test run with a large chart, 25,000 blocks | 73.83 s (build 8) | **14.11 s** (build 9) |

These results come from automated tests that use a separate test version of the same engine, not the editor window. The render time does not include showing the image on screen.

Tests in the real editor, also with 50,000 blocks:

- **Launch and render the chart until the editor settled** took 25.5 seconds (build 13), down from 40.5 seconds (build 12). Peak RSS was 688 MiB, down from 1,249 MiB.
- **Scrolling** sent about 42 updated images per second to the window, using simulated wheel input on a Retina display (build 12). A steady 60 per second has not been reached in tests.

<details>
<summary>All benchmark results</summary>

**Scrolling (builds 11 and 12):** median time to render the visible part of the chart, over 25 scroll steps. Opening, running, exporting and showing the image on screen are not included. Single steps can take longer, especially the first one after opening a chart.

| Blocks | Build 10 | Build 11 | Build 12 |
|---|---:|---:|---:|
| 1,000 | 39 ms | 1 ms | 1 ms |
| 10,000 | 506 ms | 10 ms | 1 ms |
| 50,000 | 3,082 ms | 56 ms | 3 ms |
| 100,000 | not tested | 171 ms | 5–6 ms |
| 10,000 with branches | 774 ms | 12 ms | 1 ms |

**PNG export (build 10):** total time to open, save, reopen, run and export the full chart.

| Blocks | Scale | Build 9 | Build 10 |
|---|---|---:|---:|
| 500 | 2× | 10.88 s | 1.95 s |
| 1,000 | 2× | 43.01 s | 3.14 s (0.83 s when repeated) |
| 5,000 | 2× | stopped after 59 s | 2.81 s |
| 10,000 | 2× | not tested | 6.86 s |
| 20,000 | 1× | not tested | 8.25 s |
| 30,000 | 1× | not tested | 15.28 s |

**Large charts (build 9):** total time to open, save, reopen, run and draw four views of the chart.

| Blocks | Build 8 | Build 9 | Peak memory (build 9) |
|---|---:|---:|---:|
| 10,000 | 25.77 s | 4.99 s | 263.8 MiB |
| 25,000 | 73.83 s | 14.11 s | 584.9 MiB |
| 50,000 | not tested | 35.64 s | 990.5 MiB |
| 100,000 | not tested | 96.15 s | 2.19 GiB |

All listed build 9 and build 10 tests gave the correct program output. In builds 9 to 12, images that could be compared with the previous build were identical, including all 35 scrolling images in build 12. Clicking on blocks after scrolling also gave the correct results in tests.

</details>

See [Testing and performance](docs/TESTING.md) for the full results and method.

## Known limitations

- Scrolling was tested with simulated wheel input. The feel of a physical trackpad has not been tested by hand, and very large charts can still stutter now and then.
- Scrolling, opening and exporting still take more time and memory as charts get very large.
- Physical printer output and some advanced debugging and code-generation options have not been tested.
- Moving the window between Retina and non-Retina displays is untested. Restart the app to update the scale.
- A single complex operation or a program producing very large amounts of output may still take time.
- PNG exports are limited to 268,435,456 pixels in total. Exporting a full chart of 100,000 blocks has not been confirmed, and some image viewers cannot open very tall images. A smaller export scale can help.
- Some icons look softer than the text, or differ slightly from Windows.
- Keyboard shortcuts and accessibility can differ from regular Mac apps.

See the [full test results](docs/TESTING.md) for what has been checked.

## Troubleshooting

**The app shows an error or closes:** check the log at `~/Library/Application Support/Flowgorithm-ARM64/Flowgorithm.log`.

<details>
<summary>Collect more diagnostics</summary>

Show detailed logs in Terminal:

```bash
FLOW_STDERR=1 DAISY_TRACE_EXCEPTIONS=1 FLOW_TRACE_ICONS=1 \
  "/Applications/Flowgorithm.app/Contents/MacOS/FlowgorithmARM"
```

If the display looks wrong, set `FLOW_UI_SCALE=1` in the same way to force non-Retina rendering.

</details>

Still stuck? [Open an issue](https://github.com/4ndrr/flowgorithm/issues) with your Mac model, macOS version, the steps to reproduce the problem and a small example `.fprg`. Remove personal information from logs and files first.

## More information

- [Changelog](CHANGELOG.md): what changed in each build
- [Building from source](docs/BUILDING.md): prerequisites, build commands and project structure
- [Technical overview](docs/TECHNICAL.md): how the compatibility layer works
- [Testing and performance](docs/TESTING.md): test results and benchmarks

## Credits and licensing

- **Flowgorithm** is freeware by [Devin Cook](http://www.flowgorithm.org/), who retains all rights to it.
- **DAISY 1.3** is by NullMoth Systems, under the [PolyForm Noncommercial License 1.0.0](LICENSE).
- **.NET and Windows Forms** are by Microsoft and the .NET contributors.

The [Flowgorithm EULA](http://www.flowgorithm.org/about/Flowgorithm%20-%20EULA.pdf) restricts reverse engineering and commercial redistribution. Explicit permission from the author for this converted app has not been confirmed. This repository is intended for noncommercial use only.

See the [third-party notices](THIRD_PARTY_NOTICES.md) for all components and licenses.
