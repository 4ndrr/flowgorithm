# Testing and performance

## Manual test results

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
| Switch between native and classic menu layouts and relaunch | Passed; layout changes immediately and the preference persists |
| Use native File and Program menus, zoom and Command-O | Passed; saved and reopened the chart and obtained console output **15** |
| Command-O in the classic layout | Passed; the macOS Open panel appeared |
| Save an extensionless filename inside a dotted directory | Passed; `.fprg` appended to the selected filename; roundtrip statements matched |
| Pause, resume and stop a full-speed loop configured for one billion iterations | Passed; the editor responded to all three controls |
| Execute a 500,000-iteration loop with Variable Watch open | Passed; variables updated during execution and the console displayed **500000** |
| Continue after console input between two long loops | Passed; the first loop completed 50,000 iterations, input 7 was accepted, the second completed 100,000 iterations, Variable Watch showed sum 150,000 and the execution reached its ended state |
| Breakpoint, Step and Run | Passed; console reported the breakpoint, the editor highlighted successive statements, and the resumed chart displayed **15** |
| Select all, copy, cut, paste and enter numbers using the Belgian AZERTY keyboard | Passed in a console field |
| Command-N, O, S, P, Z and Y | Passed in the editor and native file/print dialogs |
| Generate pseudocode and Python source | Passed; exported Python executed independently with output **15** |
| Native print preview and Save as PDF for a chart with two functions | Passed; two A4 pages with readable labels and selectable PDF text. The physical printer was offline. |
| Build 8 app naming and installation | Passed; the window, macOS app menu, Hide and Quit labels show Flowgorithm. DMG and ZIP contain the signed ARM64 Flowgorithm.app. |

Automated native tests separately checked stock icons and bitmap masks, independent copies, error cases, handle destruction, GDI text transparency and antialiasing, overlapping bitmap copies, 192 DPI graphics and compatible bitmap DPI, exact rectangular region clipping, and nonrectangular/fractional region fallbacks. An instrumented test build also loaded, saved, reopened and executed the example, checked classic file-dialog completion with simulated selections, and exported a PNG. In build 2, the engine test passed in both forced 1× and 2× modes, including PNG exports (121 × 329 and 226 × 616 pixels for the sample).

## Measured performance on the M1

Three alternating runs of each version used the instrumented engine with identical 2× Retina XML diagrams, including opening, saving, reopening, executing and full PNG export. These are medians, measured using macOS `/usr/bin/time -l` (peak memory footprint, decimal MB).

| Assignment blocks | Build 4 peak memory | Build 5 peak memory | Build 4 time | Build 5 time |
|---|---:|---:|---:|---:|
| 500 | 110.2 MB | 86.8 MB | 0.69 s | 0.70 s |
| 3,000 | 530.0 MB | 394.2 MB | 4.17 s | 4.13 s |

The 3,000-assignment workload used approximately **26% less peak memory** with an identical PNG SHA-256. End-to-end times were close. A separate local synthetic 2520 × 1590 pixel compositing benchmark (20 frames per pass, three passes) measured 44.55 ms per frame for the previous copy, unpremultiply and scale path and 3.34 ms for the direct premultiplied path. This measures the drawing primitive, and real editor speed also depends on layout and diagram complexity.

Reproduce the engine comparison with `python3 -B performance_test.py /path/to/build4/engine/Test engine/Test` after building both versions' instrumented engines with `engine.sh`.

## Build 7 package size

| | Build 6 | Build 7 |
|---|---:|---:|
| Installed app | 285 MB | 77 MB |
| DMG | 45 MB | 23 MB |

The smaller bundle retains its native ARM64 architecture, signed resources and normal functionality.

## Automated tests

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

Test a real app launch independently using the example and the GUI procedure in [Manual test results](#manual-test-results).
