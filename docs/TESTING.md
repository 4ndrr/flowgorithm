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

## Build 9 extreme chart stress tests

Synthetic compact FPRG files without a final newline were tested on the same M1 with 8 GB RAM at forced 2× DPI. The separate ARM64 engine uses Flowgorithm's initialized chart styles, original open/save/execute methods and the editor's viewport-rendering methods. Each linear case opens the file, saves it, reopens it, executes the chart to completion, checks the exact statement structure and output, renders the top, middle and bottom in 1001 × 801 pixel viewports, then returns to the top and verifies identical PNG bytes. Times cover the entire sequence, including the test's file-dialog regressions. Peak physical footprint comes from macOS `/usr/bin/time -l`.

| Increment assignments | Build 8 | GDI lookup optimization only | Build 9 | Build 9 peak footprint |
|---|---:|---:|---:|---:|
| 1,000 | 4.19 s | 2.53 s | 2.07 s | 69.9 MiB |
| 10,000 | 25.77 s | 6.98 s | 4.99 s | 263.8 MiB |
| 25,000 | 73.83 s | 25.88 s | 14.11 s | 584.9 MiB |
| 50,000 | — | 94.75 s | 35.64 s | 990.5 MiB |
| 100,000 | — | — | 96.15 s | 2,243.4 MiB |

For cases up to 25,000, matching Build 8 and Build 9 viewport PNGs have identical SHA-256 hashes. Saved XML is byte-identical after excluding the normal changing creation/edit/save history attributes. This is also true at 50,000 when comparing the GDI-only intermediate and Build 9. Individual measurements vary with machine load and diagram complexity.

The signed Build 9 application separately opened and displayed a real 50,000-increment document in the editor, with the Run toolbar enabled after about 22 seconds (sampled RSS 818 MiB). The 100,000-increment execution and viewport checks use the instrumented engine.

A mixed case with 10,000 executed increments and about 1,000 conditionals (including alternate branches) passed in 6.69 seconds, with a 434.1 MiB peak footprint. The 100,000-increment chart had a total height of over 10.5 million pixels; all four bounded viewport images rendered and execution returned `100000`. Full 2× PNG exports of 500 and 1,000 increments passed (241 × 53,041 pixels in 10.88 seconds and 241 × 105,541 pixels in 43.01 seconds, respectively). The complete 5,000-increment PNG export was still drawing when the test was stopped after 59 seconds; profiling showed repeated full-bitmap copies in the device-context path. Large full-image exports remain limited by their pixel dimensions and memory demands.

Reproduce the stress cases after `engine.sh`:

```bash
python3 -B stress_test.py 1000 10000 25000 50000 100000
python3 -B stress_test.py 10000 --mixed
python3 -B stress_test.py 500 1000 --export
```

The script preserves synthetic fixtures, PNGs and logs in `dist/stress/cases`, with a configurable timeout and sampled RSS guard. The icon, graphics, cache, sample engine, and 1×/2× large-file regressions also passed after both optimizations. NativeAOT used a new cache key for the changed managed assembly, and a second identical build reused the new object.

## Build 10 PNG export benchmarks

On the M1 with 8 GB RAM, the same native engine test opens, saves, reopens, executes and exports the entire initialized linear chart as a lossless PNG. Times include the complete test sequence, including the PNG export. The large-image encoder lowers the peak memory footprint by avoiding the full ImageIO pixel snapshot.

| Increment assignments | DPI | PNG dimensions | Build 9 | Build 10 | Build 10 peak footprint |
|---|---:|---|---:|---:|---:|
| 500 | 2× | 241 × 53,041 | 10.88 s | 1.95 s | 138.3 MiB |
| 1,000 | 2× | 241 × 105,541 | 43.01 s | 0.83 s | 254.4 MiB |
| 5,000 | 2× | 241 × 525,541 | Stopped after 59 s | 2.81 s | 639.3 MiB |
| 10,000 | 2× | 241 × 1,050,541 | — | 6.86 s | 1,244.1 MiB |
| 20,000 | 1× | 129 × 1,120,289 | — | 8.25 s | 1,004.3 MiB |
| 30,000 | 1× | 129 × 1,680,289 | — | 15.28 s | 1,543.9 MiB |
| 10,000 with conditionals | 1× | 329 × 656,289 | — | 6.73 s | 1,209.6 MiB |

The 500- and 1,000-increment PNG files were byte-identical to Build 9. A cold rerun of the 1,000-increment case took 3.14 seconds, and a subsequent warm rerun took 0.83 seconds. Final release retests produced byte-identical large PNGs to the earlier benchmark. An independent libpng reader compared every pixel of the 5,000-increment and mixed-chart PNGs against the ImageIO output from the intermediate shared-bitmap build; both had zero differing pixels. The same reader decoded every pixel of the 10,000, 20,000 and 30,000-increment PNGs, including visible text and shapes near the top, middle and bottom. PNG dimensions beyond the limits of some image viewers may require a smaller export scale; the native bitmap allocation limit of 268,435,456 pixels remains in place. These are engine tests of the same `Page.Create()` and `Image.Save()` calls used by the editor's bitmap export dialog. The native graphics/icon/cache tests, sample engine, 1×/2× file regressions, and 10,000- and 50,000-increment editor viewport engine regressions also passed.

```bash
python3 -B stress_test.py 500 1000 5000 10000 --export
python3 -B stress_test.py 20000 30000 --export --scale 1
python3 -B stress_test.py 10000 --mixed --export --scale 1
```

## Build 11 scrolling benchmarks

On the M1 with 8 GB RAM, the isolated ARM64 engine measured 25 viewport movements after the initial chart layout. Each case scrolls through adjacent positions near the top, middle and bottom, then returns to the start, using a 1001 × 801 pixel viewport at 2× DPI. Times measure the viewport render only; they exclude opening the document and saving the comparison PNG. The median is across the 25 movements in a single run.

| Increment assignments | Build 10 median | Build 11 median | Build 11 p95 |
|---|---:|---:|---:|
| 1,000 | 39 ms | 1 ms | 5 ms |
| 10,000 | 506 ms | 10 ms | 24 ms |
| 50,000 | 3,082 ms | 56 ms | 66 ms |
| 100,000 | — | 171 ms | 318 ms |
| 10,000 with conditionals | 774 ms | 12 ms | 23 ms |

Every matching viewport PNG (initial, near top, middle, bottom and return) was byte-identical between Build 10 and Build 11 for the 1,000, 10,000, 50,000 and conditional cases. After a fast scroll in each Build 11 case, a full refresh produced identical PNGs and matching hit-test results. The 100,000-assignment benchmark also passed these checks. The native graphics/icon/cache tests, sample engine, 1×/2× FPRG regressions and full 10,000-assignment PNG export passed. In a separate real-editor QA build with synthetic vertical and horizontal wheel messages, a wide chart scrolled right, left, down and up, returning to pixel-identical chart views after reversing the movements. Physical trackpad feel has not been manually tested. The largest documents still require more rendering time and memory per movement.

```bash
bash engine.sh
python3 -B scroll_test.py 1000 10000 50000 100000 --output dist/scroll-tests
python3 -B scroll_test.py 10000 --mixed --output dist/scroll-tests
```

## Build 12 scrolling benchmarks

The same 25-movement, 1001 × 801 pixel viewport benchmark compares the updated interval index against Build 11 on the M1. The first movement after layout includes building the index and can take longer. These measurements exclude the macOS window presentation overhead.

| Increment assignments | Build 11 median | Build 12 median | Build 12 p95 | Build 12 maximum |
|---|---:|---:|---:|---:|
| 1,000 | 1 ms | 1 ms | 2 ms | 6 ms |
| 10,000 | 10 ms | 1 ms | 2 ms | 16 ms |
| 50,000 | 56 ms | 3 ms | 5 ms | 63 ms |
| 100,000 | 171 ms | 6 ms | 18 ms | 146 ms |
| 10,000 with conditionals | 12 ms | 1 ms | 2 ms | 12 ms |

All 35 corresponding viewport PNGs matched Build 11 byte for byte, including the comparison after forced refresh. Hit-testing results matched at every tested chart size. A separate index test matched 500 randomized queries against exhaustive scans. The 100,000-assignment run overlapped compilation, which may have increased its timings. Peak footprint in that run was approximately 1.8 GiB.

A repeat using the final build and the extended execution auto-scroll checks passed all five chart cases. The final 50,000- and 100,000-assignment median viewport render times were 3 ms and 5 ms, with p95 times of 7 ms and 10 ms and maxima of 91 ms and 130 ms. All 35 viewport PNGs still matched Build 11. Native graphics and stock icon tests, cache invalidation and cache self-tests, FPRG roundtrip and execution, 1×/2× FPRG regressions and the 10,000-assignment PNG export passed. The exported PNG was byte-identical to Build 10.

An instrumented real editor test on a 2520 × 1858 pixel Retina window submitted 180 synthetic wheel increments over approximately 3 seconds. On the 50,000-assignment chart, the interval index alone produced 22.5 changed window-surface presentations per second, skipping idle command-state refreshes increased this to 31.5, and IOSurface presentation increased it to 42.3, with a median interval of 16.2 ms. The captured window before and after the synthetic scrolling displayed the expected flowchart and controls. This counts changed submitted surfaces and does not measure the display's physical refresh or a manually operated trackpad. Occasional longer intervals remain, and a steady 60 FPS has not been established.

## Build 13 document loading and memory benchmarks

On the local M1 with 8 GB RAM and macOS 27.3, the independent ARM64 engine timed document opening and the first viewport separately at 2× DPI. Measurements use the same generated FPRG files and a 1001 × 801 pixel viewport. Peak footprint includes opening and first-view rendering. Each row is a single run of each build.

| Chart | Open Build 12 | Open Build 13 | First viewport Build 12 | First viewport Build 13 | Peak footprint Build 12 | Peak footprint Build 13 |
|---|---:|---:|---:|---:|---:|---:|
| 1,000 assignments | 93 ms | 36 ms | 87 ms | 45 ms | 52.9 MiB | 41.4 MiB |
| 10,000 assignments | 982 ms | 359 ms | 1,136 ms | 595 ms | 219.5 MiB | 116.7 MiB |
| 50,000 assignments | 5,959 ms | 2,023 ms | 6,111 ms | 3,905 ms | 868.8 MiB | 411.8 MiB |
| 100,000 assignments | 11,851 ms | 4,632 ms | 14,154 ms | 7,838 ms | 1,667.8 MiB | 658.8 MiB |
| 10,000 with conditionals | 1,408 ms | 543 ms | 1,573 ms | 955 ms | 318.4 MiB | 133.5 MiB |
| 10,000 distinct expressions | 1,286 ms | 547 ms | 1,576 ms | 854 ms | 205.9 MiB | 121.4 MiB |
| 50,000 distinct expressions | 6,940 ms | 3,462 ms | 8,622 ms | 5,861 ms | 895.8 MiB | 419.0 MiB |

All seven corresponding viewport PNGs were byte-identical between Build 12 and Build 13. The distinct-expression cases prevent measuring exclusively cached expression strings.

The real editor was also launched in an isolated data directory with the 50,000-assignment file and a 2520 × 1858 pixel Retina window. First chart frame time was measured from process launch; ready time was taken when the chart was displayed and process CPU was below 8% for three consecutive half-second samples. Peak RSS was sampled during the run. The two ready-state viewport regions, excluding the toolbar and status bar, matched byte for byte.

| Real editor measurement | Build 12 | Build 13 |
|---|---:|---:|
| First chart frame | 21.45 s | 13.84 s |
| Editor ready | 40.51 s | 25.53 s |
| Peak RSS | 1,249.2 MiB | 687.8 MiB |

In the repeated full open/save/reopen/execute/viewport stress test, 100,000 assignments completed in 72.28 seconds at a 553.1 MiB peak physical footprint. The preceding local Build 12 regression run took 95.81 seconds and reached 2,259.8 MiB. The 50,000-assignment full stress case completed in 23.33 seconds at 304.5 MiB. All 35 Build 12 scroll regression PNGs, 20 comparable stress viewport images and three comparable full export PNGs matched Build 13 byte for byte. The font/graphics/icon, cache, FPRG, interpreter, generated Python, and print SVG tests also passed.

Reproduce the isolated benchmark after `engine.sh`:

```bash
python3 -B load_test.py 1000 10000 50000 100000 --output dist/load-tests
python3 -B load_test.py 10000 --mixed --output dist/load-tests
python3 -B load_test.py 10000 50000 --unique --output dist/load-tests
```

## Build 14 trackpad checks

A separate real-editor QA executable sent the private two-axis scroll and magnification messages to the normal editor handler, followed by its zoom-out and zoom-in shortcut commands. All four stages completed and produced three distinct chart views; zooming out and back in returned to the same chart-view checksum. The release executable also passed the ordinary Finder document launch test. These are synthetic gesture messages; physical pinch behavior and sustained 60 FPS require further testing.

## Build 15 trackpad checks

The synthetic native QA probe ran 180 precise scroll events over approximately 3 seconds against a 50,000-assignment chart on the M1 at 2× UI scale. The instrumented executable counted distinct chart surface submissions, which can differ from physical display frames.

| | Build 14 | Build 15 |
|---|---:|---:|
| Changed chart frames per second | 49.0 | 56.7 |
| Median interval between changed frames | 15.7 ms | 15.1 ms |
| 95th percentile frame interval | 33.1 ms | 24.5 ms |

A separate real-editor pinch probe invokes the Cocoa phase handler, checks that the preview scales continuously and leaves the chart layout intact, then checks the final sharp redraw, cancellation and both keyboard zoom messages. The test can be run after `bash build.sh`:

```bash
python3 -B ci/trackpad_gui.py dist/trackpad-test
```

The test is also included in the ARM64 GitHub Actions matrix. Actual touchpad feel and display presentation cadence require physical testing.


## Build 7 package size

| | Build 6 | Build 7 |
|---|---:|---:|
| Installed app | 285 MB | 77 MB |
| DMG | 45 MB | 23 MB |

The smaller bundle retains its native ARM64 architecture, signed resources and normal functionality.

## GitHub Actions compatibility tests

The [macOS ARM64 compatibility workflow](https://github.com/4ndrr/flowgorithm/actions/workflows/macos-tests.yml) runs on pushes to `main`, pull requests and new published releases. Pushes and pull requests that only change `README.md`, `CHANGELOG.md` or files in `docs/` are skipped. It can also be started manually for a particular release. The free Apple Silicon runner matrix is `macos-15`, `macos-26`, and `xcode-27`. Each job records the actual macOS version and architecture. The macOS 13 and 14 runner images have been retired.

Each runner downloads and checks the published DMG and ZIP, verifies their SHA-256 checksums, code signatures, ARM64 architecture, document association and matching executable, and launches the actual app. The launch test opens a small `.fprg` via Launch Services and then a much larger chart with a Unicode filename in the same running editor; it checks the actual GDI window pixels using DAISY's snapshot diagnostic. The same test also runs against a fresh source build using the pinned DAISY kit and .NET SDK.

The independent test engine exercises icons, clipping, alpha blending, Retina DPI, cache invalidation, XML open/save/reopen, execution and outputs, functions and parameters, return values, arrays, while/do loops, conditional branches and string conversion, generated Python (executed independently and compared with the engine output), function-by-function print SVG output, interpreter step/pause/resume/stop controls, PNG exports at 1× and 2×, scrolling and execution auto-scroll up to 100,000 assignments, and document open and first-viewport benchmarks for repeated, mixed and distinct expressions. Logs, viewport PNGs and diagnostic window snapshots are uploaded for each OS, including on failure. Each matrix job tests independently. The 100,000-assignment full open/save/reopen/execute case has a 3 GiB RSS guard on hosted runners; smaller stress cases retain the 2,300 MiB guard. Measured peak RSS and physical footprint are reported in the logs.

The hosted OS tests use virtualized Apple Silicon hardware and validate compatibility and correctness. Manual tests are still required for physical trackpad feel, monitor transitions, attached printers and interactive UI features outside the automated suite. The workflow does not modify Gatekeeper or SIP. A passing run records test results only for the actual runner versions used.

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
