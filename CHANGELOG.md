# Changelog

All builds are based on Flowgorithm 4.5.0. Downloads are on the [releases page](https://github.com/4ndrr/flowgorithm/releases).

## Build 15

- Added a continuously magnified, clipped Core Animation preview during pinch gestures. Recalculate the original chart layout and restore crisp text once the gesture finishes. Cancelled gestures release the temporary image.
- Optimized rectangular bitmap clips and opaque ARM64 pixel copies during chart rendering and window presentation.
- In one synthetic 50,000-assignment editor scroll test, changed chart frames increased from 49.0 to 56.7 per second. These are submitted surface updates, so physical display refresh rates may differ.
- Extended the GitHub Actions workflow with a real-editor synthetic scroll, pinch, cancellation and keyboard zoom test.

## Build 14

- Precise trackpad scrolling applies both axes in one viewport update and combines adjacent queued pixel deltas.
- Native macOS pinch gestures accumulate magnification into bounded zoom steps, using the existing high-resolution chart renderer and preserving the approximate chart position beneath the pointer.
- Added Command–`-` to zoom in and Command–`)` to zoom out in the editor, matching the requested keyboard layout.

## Build 13

- Reused the default canvas font and a per-thread measurement surface; individual drawing canvases allocate private graphics contexts when they actually render.
- Added bounded text-measurement caches for the editor's canvas and label measurement modes, keyed by font and cleared on font changes.
- For a 100,000-assignment benchmark, document open time dropped from 11.85 to 4.63 seconds and peak memory during opening and initial viewport rendering fell from 1,668 to 659 MiB.
- Verified repeated, mixed and unique-expression charts with identical viewport PNGs. The 50,000-assignment real-editor launch settled in 25.5 seconds, compared with 40.5 seconds in Build 12, using 45% less peak RSS.

## Build 12

- Indexed absolute drawing bounds for large chart containers, preserving drawing order and updating only visible chart elements while scrolling.
- Avoided redundant toolbar and menu refreshes during cached idle scrolling and transferred opaque window snapshots directly to Core Animation using IOSurface.
- Measured a 50,000-assignment median viewport render of 3 ms, down from 56 ms in Build 11. The 100,000-assignment case reached 6 ms. All 35 comparison PNGs matched Build 11 byte for byte.

## Build 11

- Reused the existing flowchart layout during scrolling, translating viewport coordinates and skipping off-screen nested drawing surfaces.
- Preserved the editor's chart positioning and selection logic while making vertical and horizontal wheel/trackpad input proportional and combining adjacent queued wheel events.
- Tested 25 scroll positions per case, up to 100,000 assignments, with pixel-identical viewport images and matching hit tests after a full redraw.

## Build 10

- Removed full-image copies on every text draw into internally owned ARGB/PArgb bitmaps, retaining alpha and the conversion path for other image formats.
- Added bounded scanline PNG encoding for large images, reducing peak memory and supporting PNG heights beyond one million pixels.
- Verified identical 500- and 1,000-assignment PNGs, pixel-identical 5,000-assignment and mixed-chart exports, and complete PNG exports with 10,000 assignments at 2× and 30,000 assignments at 1×.

## Build 9

- Reduced repeated native function lookups during chart text measurement.
- Optimized FPRG serialization of large statement lists while retaining the existing XML format.
- Added reproducible stress tests for opening, saving, reopening, executing and rendering extremely large charts, with isolated memory and time guards.

## Build 8

- The macOS application is named **Flowgorithm**, including its app bundle, menus, Dock label and installer. Download filenames are now `Flowgorithm.dmg` and `Flowgorithm.zip`.
- Retains the existing Apple Silicon bundle identifier so application preferences and document associations carry over.

## Build 7

- Full Speed executes in short time slices and continues through the editor timer, allowing the interface to process pause, resume and stop requests.
- Throttled the interpreter’s repeated nested message loops and variable-watch redraws during full-speed execution. Added an integer-rectangle fast path for window clip conversion.
- Fixed queued keyboard modifier and character handling and mapped virtual letter keys to the active macOS keyboard layout.
- Replaced the Windows printing workflow with macOS print preview and PDF export. Each function is rendered independently, with corrected SVG text positioning and Retina font scaling.
- Reduced installed size from about 285 MB to 77 MB by trimming unused NativeAOT roots and stripping local/debug symbols from the signed distribution executable. The DMG is about 23 MB.
- Verified Python generation and export, debugger controls and multi-page PDF output.

## Build 6

- File, Edit, Program, Appearance, Window, Tools and Help appear in the native macOS menu bar by default.
- Switch between the macOS and classic in-window menu with **Use macOS Menu Bar** in the application or Appearance menu. The change is immediate and the preference persists between launches.
- Native menu items reuse the original Flowgorithm commands and synchronize availability, checked states, submenus, translations and shortcut keys.
- Fixed automatic `.fprg` extension handling when a selected directory contains periods.
- Tested switching layouts, relaunching with the chosen layout, native menu commands, Command-O in both layouts, and saving, reopening and executing a chart.

## Build 5

- Reduced memory consumption during editing and large diagram exports. Direct premultiplied-alpha compositing avoids intermediate viewport copies, and drawing into a bitmap uses only the intersected rows.
- Large native image allocations now participate in .NET garbage-collection memory-pressure accounting. Temporary font-layout objects are released within their drawing operations.
- Avoided redundant layout passes during editor refresh. The existing high-resolution display quality is retained automatically.
- Opened a 3,000-assignment flowchart in the editor, scrolled the full diagram, zoomed in and out, and executed it to produce **3000**. Automated large-diagram exports were byte-identical to build 4.

See the [benchmarks](docs/TESTING.md#measured-performance-on-the-m1).

## Build 4

- Open `.fprg` documents directly by double-clicking them in Finder, even when Flowgorithm M1 is already running.
- Finder identifies the files as Flowgorithm Documents. Paths containing spaces and non-ASCII characters are supported.
- Document requests wait until active dialogs close, and unsaved changes prompt for confirmation before replacing the current chart.

## Build 3

- Fixed a reproducible freeze when a valid `.fprg` file ends immediately after its final XML tag. Some editors save files without a final newline.
- Regression tests open, save, reopen, execute and export diagrams containing 500 assignment blocks, including compact XML files with no final newline, at both 1× and 2× display scales.
- Interactive tests include branching, function calls, console input and string manipulation.

## Build 2

- Retina rendering at 192 DPI on a 2× display, with sharper editor text, charts, menus and toolbar icons.
- Transparent statement icons in the insertion palette and properties dialogs, including antialiased edges.
- Safer handling of temporary bitmap copies, graphics contexts and failed drawing allocations.
- The release contains the complete standalone app and has been retested on an Apple M1.

## Build 1

- Initial native ARM64 compatibility build.
