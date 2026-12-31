# Flowgorithm M1

**Flowgorithm 4.5 on Apple Silicon, compiled ahead of time to native ARM64 machine code.**

A community compatibility build of Devin Cook's [Flowgorithm](https://www.flowgorithm.org/), using [DAISY 1.3](https://github.com/nullmoth/daisy/releases/tag/v1.3) and .NET NativeAOT. The original visual flowchart editor and interpreter run in a macOS application bundle.

[Download the latest release](https://github.com/4ndrr/flowgorithm-m1/releases/latest)

### What's new in ARM64 build 5

- Reduced memory consumption during editing and large diagram exports. Direct premultiplied-alpha compositing avoids intermediate viewport copies, and drawing into a bitmap uses only the intersected rows.
- Large native image allocations now participate in .NET garbage-collection memory-pressure accounting. Temporary font-layout objects are released within their drawing operations.
- Avoided redundant layout passes during editor refresh. The existing high-resolution display quality is retained automatically.
- Opened a 3,000-assignment flowchart in the editor, scrolled the full diagram, zoomed in and out, and executed it to produce **3000**. Automated large-diagram exports were byte-identical to build 4.

### Measured performance on the M1

Three alternating runs of each version used the instrumented engine with identical 2× Retina XML diagrams, including opening, saving, reopening, executing and full PNG export. These are medians, measured using macOS `/usr/bin/time -l` (peak memory footprint, decimal MB).

| Assignment blocks | Build 4 peak memory | Build 5 peak memory | Build 4 time | Build 5 time |
|---|---:|---:|---:|---:|
| 500 | 110.2 MB | 86.8 MB | 0.69 s | 0.70 s |
| 3,000 | 530.0 MB | 394.2 MB | 4.17 s | 4.13 s |

The 3,000-assignment workload used approximately **26% less peak memory** with an identical PNG SHA-256. End-to-end times were close. A separate local synthetic 2520 × 1590 pixel compositing benchmark (20 frames per pass, three passes) measured 44.55 ms per frame for the previous copy, unpremultiply and scale path and 3.34 ms for the direct premultiplied path. This measures the drawing primitive, and real editor speed also depends on layout and diagram complexity.

Reproduce the engine comparison with `python3 -B performance_test.py /path/to/build4/engine/Test engine/Test` after building both versions' instrumented engines with `engine.sh`.

### What's new in ARM64 build 4

- Open `.fprg` documents directly by double-clicking them in Finder, even when Flowgorithm M1 is already running.
- Finder identifies the files as Flowgorithm Documents. Paths containing spaces and non-ASCII characters are supported.
- Document requests wait until active dialogs close, and unsaved changes prompt for confirmation before replacing the current chart.

### What's new in ARM64 build 3

- Fixed a reproducible freeze when a valid `.fprg` file ends immediately after its final XML tag. Some editors save files without a final newline.
- Regression tests open, save, reopen, execute and export diagrams containing 500 assignment blocks, including compact XML files with no final newline, at both 1× and 2× display scales.
- Interactive tests include branching, function calls, console input and string manipulation.

### What's new in ARM64 build 2

- Retina rendering at 192 DPI on a 2× display, with sharper editor text, charts, menus and toolbar icons.
- Transparent statement icons in the insertion palette and properties dialogs, including antialiased edges.
- Safer handling of temporary bitmap copies, graphics contexts and failed drawing allocations.
- The release contains the complete standalone app and has been retested on an Apple M1.

This is unofficial and provided free of charge. See [Third-party notices](THIRD_PARTY_NOTICES.md).

## Quick start

1. Download [Flowgorithm-M1-arm64.dmg](https://github.com/4ndrr/flowgorithm-m1/releases/latest/download/Flowgorithm-M1-arm64.dmg).
2. Double-click the DMG in Finder.
3. Drag **Flowgorithm M1** onto the **Applications** folder shown in the installer, then eject the disk image.
4. Open Flowgorithm M1 from Applications.
5. To try the editor, download [Somtest.fprg](Somtest.fprg) and double-click it in Finder. Click the green Run button. The console should show `15`.

If another app is already the default for `.fprg` files, select an FPRG file in Finder, press Command-I, and choose **Flowgorithm M1** under **Open with**. Choose **Change All…** if you want to use Flowgorithm M1 for every FPRG file.

A [ZIP download](https://github.com/4ndrr/flowgorithm-m1/releases/latest/download/Flowgorithm-M1-arm64.zip) is also available for manual extraction. Both downloads contain the same standalone app bundle and component licenses. No DAISY installation, Windows virtual machine, Wine, Rosetta, or separately installed .NET runtime is required to run the prebuilt app.

### System requirements

| Requirement | Details |
|---|---|
| Hardware | Apple Silicon (arm64), tested on an M1 |
| Operating system | Bundle targets macOS 13 or later; interactive testing was performed on the M1 in a single macOS environment (27.3) |
| Approximate download | 30 MB DMG or 29 MB ZIP; app is approximately 160 MB installed |
| Signing | Valid local ad-hoc signature; no Apple Developer ID notarization |

Apple Silicon Macs other than the M1 and older macOS releases have not yet been independently tested. Intel Macs are outside the target architecture. A freshly downloaded, unnotarized app can be blocked by Gatekeeper. Leave macOS protections enabled. Only proceed with the macOS per-application approval interface if you trust the release's provenance. See Apple's [guidance on opening apps](https://support.apple.com/en-us/102445).

Confirm the release file's SHA-256 using the accompanying checksum:

```bash
shasum -a 256 Flowgorithm-M1-arm64.dmg
```

The published checksums are for the disk image and ZIP as downloaded. Each has a separate SHA-256 file. This is a compatibility build and is supplied as-is.

## What works

The following operations were tested against the built app on an Apple M1, using the normal editor interface.

| Operation | Result |
|---|---|
| Launch the app and display the editor | Passed |
| Render the Main/End nodes and a loaded flowchart | Passed |
| Open an existing `.fprg` using the macOS Open panel | Passed |
| Run a for-loop that sums 1 through 5 | Console displayed **15** |
| Double-click an assignment and edit the expression | Passed |
| Save the edited chart; reopen and execute it | Changed initial sum to 10; console displayed **25** |
| Create a flowchart in a blank document | Passed |
| Add an Output instruction using the insertion palette | Passed |
| Save a new `.fprg` file with the native Save panel | Passed |
| Execute the new chart | `6 * 7` displayed **42** |
| Verify the app signature and machine architecture | Passed; thin Mach-O ARM64 |
| Check the saved XML against the changes | Passed |
| Retina display at 2× with mouse hit testing | Passed in the editor and statement palette |
| Transparent icons in the insertion palette and Output properties | Passed visually |
| Command-O opens the macOS picker | Passed |
| Open a file without a final newline | Passed after the build 3 parser fix |
| Large chart with 500 assignment blocks | Passed; output **500**, reopened and exported in automated tests |
| Branching, function calls and console input | Passed in a local interactive encoding exercise |
| Open an FPRG by double-clicking in Finder, with the app initially closed | Passed |
| Open another FPRG while the app is running, with a filename containing spaces and accents | Passed; console displayed **25** |
| Cancel an external document open with unsaved edits | Passed; changes were preserved |
| External open requested while an assignment properties dialog is displayed | Passed; the requested file opened after dismissing the dialog |
| Open, scroll, zoom and execute a chart with 3,000 assignment blocks in the editor | Passed; console displayed **3000** |
| Open, save, reopen, execute and export 3,000 assignment blocks at 2× DPI | Passed; same PNG SHA-256 as build 4, with reduced peak memory |

Automated native tests separately checked stock icons and bitmap masks, independent copies, error cases, handle destruction, GDI text transparency and antialiasing, overlapping bitmap copies, and 192 DPI graphics and compatible bitmap DPI. An instrumented test build also loaded, saved, reopened and executed the example, checked classic file-dialog completion with simulated selections, and exported a PNG. In build 2, the engine test passed in both forced 1× and 2× modes, including PNG exports (121 × 329 and 226 × 616 pixels for the sample).

### Known limitations

This is an experimental compatibility build. The display scale is selected at launch from the primary display. Moving between Retina and non-Retina displays during a session has not been tested; relaunch to select the scale again. Some original bitmap artwork is naturally lower resolution than the Retina-rendered text and chart. The complete Windows stock icon catalog is approximated with locally drawn equivalents. Advanced flowchart features, input, debugging, printing, source-code generation, all commands and shortcuts, and other integrations have not been comprehensively tested. Very long-running programs in Full Speed execute synchronously in the original GUI and can delay UI interaction. The editor uses Flowgorithm's existing WinForms interface through DAISY's compatibility layer, so macOS accessibility and keyboard behavior can differ. The app is currently ad-hoc signed.

## Technical overview

Flowgorithm is a .NET Windows application. DAISY's netfix stage makes the managed assemblies usable by NativeAOT, which compiles them to native ARM64 code. DAISY's host implementation provides the Win32 calls and maps graphics and file dialogs to macOS.

The changes in `daisy.patch` and the managed patch utility in `il/` address the following compatibility defects.

### 1. Stock system icons and the masked startup exception

Originally, `SHGetStockIconInfo` returned `E_FAIL` (0x80004005). WinForms then threw a COM exception while constructing a ThreadExceptionDialog, concealing the original startup exception.

The ARM64 implementation fills the correctly aligned 544-byte `SHSTOCKICONINFO` structure and creates icon handles with proper ownership. `SHDefExtractIconW` supports the location-and-size route used by .NET. Copying, destruction and bitmap-mask conversion operate on valid DAISY icon handles. No external icon downloads are required.

The original exception was a FileNotFoundException during WinForms product version lookup. NativeAOT reports a module name of `<Unknown>`. The managed patch redirects the file-version lookup to DAISY's assembly-location helper, using the original executable packaged as a local version resource.

WinForms logs the exception **before constructing its error dialog**.

### 2. Open and save dialogs

The macOS picker returned a selection, but some WinForms paths did not acknowledge the selected filename. The compatibility layer sends the classic `CDN_FILEOK` notification and supports the relevant file-dialog event callback. The managed patch restores the Span overload of `Path.GetExtension`, avoiding an invalid IL stack during filename validation.

### 3. Finder document opening

The app declares an imported FPRG document type and an Editor role in its Info.plist. Cocoa's application delegate receives Finder file-open events and queues them until the WinForms editor is ready. The editor processes the paths on its UI thread, reusing the normal open workflow, its unsaved-changes check and chart refresh. The existing editor displays a single document at a time.

### 4. XML file loading

The original XML tokenizer converts the end-of-file result from `TextReader.Peek()` to NUL. The invariant-culture string comparison used for XML punctuation can ignore NUL, causing the token scan to read indefinitely when the last character is `>`. Build 3 uses ordinal case-insensitive prefix comparison for these literal XML tokens. Valid files with or without a final newline now terminate the scan correctly without changing their contents.

### 5. Graphics

The graphics layer retains its clip-mask storage through drawing. The rendered chart is copied to the destination device context, correcting a white canvas in the editor.

Build 2 enables a high-resolution Cocoa backing surface and selects a 1× or 2× Windows drawing coordinate space at startup. Window placement, mouse coordinates, screen metrics, fonts, graphics DPI and menu positions are adjusted together. This gives the WinForms editor actual 2× raster rendering on a Retina display.

GDI operations on transparent GDI+ image-backed device contexts now preserve premultiplied alpha, including untouched pixels and text antialiasing. Releasing a device context no longer makes the transparent background opaque. Self-overlapping bitmap copies also release their temporary object through the GDI handle registry, and unsuccessful drawing allocations are checked.

### 6. Rendering performance and memory management

Build 5 passes premultiplied pixels directly to the GDI compositor for 1:1 drawing, retaining the device clip and source-over alpha blending. Higher-level GDI+ image snapshots own a single copied pixel buffer, with cropped drawing copying only the source rectangle. Bitmap painters operate on the intersected row band while preserving the original stride and coordinate system. The native graphics tests cover the row offset, clipping, independent snapshot ownership and alpha blending.

The `System.Drawing.Image` managed wrapper accounts for native image storage of at least 256 KiB via `GC.AddMemoryPressure` and balances it with `GC.RemoveMemoryPressure` during disposal or finalization. Native text layout also releases temporary Cocoa objects promptly. The editor reuses the result of its chart-image lookup within a redraw, eliminating a duplicate layout call.

### 7. Build cache

The Windows-layer cache includes source and header content, compiler version, SDK root, and deployment target. The patched managed assemblies participate in the NativeAOT cache key. Changed C/header input keys were verified, as were NativeAOT cache misses for changed assemblies and reuse after unchanged managed inputs. `ONLY_CACHE=1` is helpful for native-only relinking when the matching managed object already exists.

## Rebuild locally from source

The Git history contains the compatibility patches and build tooling. The original Windows executable and DAISY binaries are not vendored in the repository. The public prebuilt download is the Release asset.

For developers who want to reproduce the conversion:

### Prerequisites

- Apple Silicon Mac with Apple's Command Line Tools installed.
- Python 3 and the ARM64 .NET SDK 7.0.317 (used for the Mono.Cecil patch utility in `il/`). The NativeAOT compiler and runtime used for the app are .NET 8.0.34.
- A [DAISY 1.3](https://github.com/nullmoth/daisy/releases/tag/v1.3) installation with its kit initialized. The testing baseline used the installed kit. DAISY downloads pinned NativeAOT packages from NuGet when necessary.
- The [Flowgorithm 4.5 executable-only package](https://www.flowgorithm.org/download/). Use your own lawful copy and review the upstream EULA.
- Several GB of free disk space.

### Build commands

```bash
git clone https://github.com/4ndrr/flowgorithm-m1.git
cd flowgorithm-m1

# Only needed if your DAISY data and Flowgorithm executable are elsewhere:
# export DAISY_SOURCE="$HOME/Library/Application Support/DAISY"
# export FLOW_EXE="/path/to/Flowgorithm.exe"

bash prepare.sh
bash build.sh
bash bundle.sh
```

`prepare.sh` copies the kit and original executable into the checkout, makes a backup of the kit and applies the patch. It verifies the original executable against the tested SHA-256. It does not modify the installed DAISY application or data.

`build.sh` builds the managed patch helper, runs DAISY's compiler with `--arch arm64` and stores temporary objects and cache data in the checkout. The build downloads missing runtime packages via DAISY's pinned-hash fetcher. A first build can take several minutes.

`bundle.sh` creates `dist/Flowgorithm M1.app`, includes license notices, signs it ad hoc, and checks its architecture and signature. For subsequent packaging runs, move the existing bundle elsewhere or set `FLOW_OUT` to a new directory.

### Build the DMG installer

After building the app using `bundle.sh`, install the packaging-only dependency in a local virtual environment and create the image:

```bash
python3 -m venv dist/dmg-venv
dist/dmg-venv/bin/python -m pip install dmgbuild==2.0.0
DMG_PYTHON="$PWD/dist/dmg-venv/bin/python" bash dmg.sh
```

This recipe was tested on macOS 27.3. It creates a compressed read-only DMG with a Retina-ready drag-and-drop layout and an Applications shortcut. The script mounts the finished image, verifies its app signature and ARM64 executable, compares the executable with the source app, ejects the image and writes its SHA-256 checksum. You may pass an alternate app path and output path to `dmg.sh`. The app uses its existing ad-hoc signature.

> The tested combination is pinned to DAISY 1.3 and Flowgorithm 4.5.0. A newer DAISY release may change the patch targets. The patch checks must succeed before the build can proceed.

### Tests

Run after preparing the isolated copy:

```bash
bash icon_test.sh
bash graphics_test.sh
python3 -B DAISY/kit/tools/buildcache.py --selftest
python3 -B cache_test.py
```

Following a successful build, a separate engine test can be compiled with:

```bash
bash engine.sh
python3 validate.py
python3 large_test.py
```

The test uses temporary files under `engine/`. It substitutes predetermined file-panel selections only in the separate test binary. The Release app uses the ordinary system pickers. The test binary is not distributed. The large-file regression test creates synthetic inputs in temporary folders and verifies XML roundtrips, execution results, and PNG export.

Test a real app launch independently using the example and the GUI procedure in **What works**.

## Troubleshooting

If an older build hangs when opening an FPRG that has no newline after its final XML tag, update to ARM64 build 3 or later. This specific hang has been reproduced and fixed.

The app creates its own data directory:

```text
~/Library/Application Support/Flowgorithm-ARM64/
```

For normal app launches, exceptions are logged to `Flowgorithm.log` in that directory. The environment variable `FLOW_STDERR=1` directs logs to the terminal instead. To capture more diagnostics:

```bash
FLOW_STDERR=1 DAISY_TRACE_EXCEPTIONS=1 FLOW_TRACE_ICONS=1 \
  "/Applications/Flowgorithm M1.app/Contents/MacOS/FlowgorithmARM"
```

Adapt the path to your actual installation. To temporarily force the 1× compatibility rendering mode for diagnosis, launch the executable with `FLOW_UI_SCALE=1`. The app uses automatic display detection by default.

Share a small example `.fprg`, the macOS version, Mac chip, exact reproduction instructions, and the relevant exception message when opening a GitHub issue. Remove any personal paths and document metadata from logs and samples before sharing them.

## Project structure

- `daisy.patch` — DAISY Win32, graphics, file dialog, managed launcher and cache changes.
- `dmg.sh` / `installer/` — reproducible macOS drag-and-drop DMG packaging and layout.
- `il/` — managed compatibility patch and separate test harness.
- `graphics_test.sh` / `graphics_test.m` — isolated native tests for transparent drawing, bitmap copies and display DPI.
- `prepare.sh`, `build.sh`, `bundle.sh` — local, isolated build workflow.
- `icon_test.sh`, `cache_test.py`, `engine.sh`, `validate.py` — regression tests.
- `Somtest.fprg` — small flowchart with a known result.
- `licenses/` and `THIRD_PARTY_NOTICES.md` — component license information.

## Credits and licensing

Flowgorithm is freeware by **Devin Cook**. The project is unaffiliated with the original author and the upstream DAISY project. DAISY 1.3 is provided by NullMoth Systems under the PolyForm Noncommercial License 1.0.0. .NET NativeAOT and Windows Forms are from Microsoft and the .NET contributors.

See the [third-party notices](THIRD_PARTY_NOTICES.md), [DAISY license](LICENSE), and [Flowgorithm EULA](https://www.flowgorithm.org/documentation/Flowgorithm%20-%20EULA.pdf). Flowgorithm's EULA restricts reverse engineering and commercial redistribution. Explicit permission for the transformed ARM64 application has not been independently confirmed. All distribution in this repository is intended to be noncommercial. The original copyrights and ownership remain with their respective holders.
