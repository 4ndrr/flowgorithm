# Technical overview

Flowgorithm is a .NET Windows application. DAISY's netfix stage makes the managed assemblies usable by NativeAOT, which compiles them to native ARM64 code. DAISY's host implementation provides the Win32 calls and maps graphics and file dialogs to macOS.

The changes in `daisy.patch` and the managed patch utility in `il/` address the following compatibility defects.

## 1. Stock system icons and the masked startup exception

Originally, `SHGetStockIconInfo` returned `E_FAIL` (0x80004005). WinForms then threw a COM exception while constructing a ThreadExceptionDialog, concealing the original startup exception.

The ARM64 implementation fills the correctly aligned 544-byte `SHSTOCKICONINFO` structure and creates icon handles with proper ownership. `SHDefExtractIconW` supports the location-and-size route used by .NET. Copying, destruction and bitmap-mask conversion operate on valid DAISY icon handles. No external icon downloads are required.

The original exception was a FileNotFoundException during WinForms product version lookup. NativeAOT reports a module name of `<Unknown>`. The managed patch redirects the file-version lookup to DAISY's assembly-location helper, using the original executable packaged as a local version resource.

WinForms logs the exception **before constructing its error dialog**.

## 2. Open and save dialogs

The macOS picker returned a selection, but some WinForms paths did not acknowledge the selected filename. The compatibility layer sends the classic `CDN_FILEOK` notification and supports the relevant file-dialog event callback. The managed patch calls DAISY's Windows-path-compatible `GetExtension(string)` before converting the result to a span, restoring the IL stack contract and preserving dotted Windows directory names during automatic extension handling.

## 3. Finder document opening

The app declares an imported FPRG document type and an Editor role in its Info.plist. Cocoa's application delegate receives Finder file-open events and queues them until the WinForms editor is ready. The editor processes the paths on its UI thread, reusing the normal open workflow, its unsaved-changes check and chart refresh. The existing editor displays a single document at a time.

## 4. XML file loading

The original XML tokenizer converts the end-of-file result from `TextReader.Peek()` to NUL. The invariant-culture string comparison used for XML punctuation can ignore NUL, causing the token scan to read indefinitely when the last character is `>`. Build 3 uses ordinal case-insensitive prefix comparison for these literal XML tokens. Valid files with or without a final newline now terminate the scan correctly without changing their contents.

## 5. Graphics

The graphics layer retains its clip-mask storage through drawing. The rendered chart is copied to the destination device context, correcting a white canvas in the editor.

Build 2 enables a high-resolution Cocoa backing surface and selects a 1× or 2× Windows drawing coordinate space at startup. Window placement, mouse coordinates, screen metrics, fonts, graphics DPI and menu positions are adjusted together. This gives the WinForms editor actual 2× raster rendering on a Retina display.

GDI operations on transparent GDI+ image-backed device contexts now preserve premultiplied alpha, including untouched pixels and text antialiasing. Releasing a device context no longer makes the transparent background opaque. Self-overlapping bitmap copies also release their temporary object through the GDI handle registry, and unsuccessful drawing allocations are checked.

## 6. Rendering performance and memory management

Build 5 passes premultiplied pixels directly to the GDI compositor for 1:1 drawing, retaining the device clip and source-over alpha blending. Higher-level GDI+ image snapshots own a single copied pixel buffer, with cropped drawing copying only the source rectangle. Bitmap painters operate on the intersected row band while preserving the original stride and coordinate system. The native graphics tests cover the row offset, clipping, independent snapshot ownership and alpha blending.

The `System.Drawing.Image` managed wrapper accounts for native image storage of at least 256 KiB via `GC.AddMemoryPressure` and balances it with `GC.RemoveMemoryPressure` during disposal or finalization. Native text layout also releases temporary Cocoa objects promptly. Build 7 converts pixel-aligned rectangular clip regions directly to GDI region bands and fills only the affected rows when a coverage mask is needed. Curved, fractional and nonrectangular combinations retain the general coverage renderer. The editor reuses the result of its chart-image lookup within a redraw, eliminating a duplicate layout call.

Build 9 caches the GDI+ layer's fixed native function resolutions per thread. Chart layout repeatedly acquires and releases device contexts for text measurement, so this avoids scanning the full export table for each operation. `il/XmlSave.cs` also replaces repeated concatenation of the accumulated XML body with `StringBuilder` appends. The existing child serialization, indentation, escaping and closing tags are retained.

Build 10 borrows internally owned ARGB/PArgb pixel storage for the lifetime of an image-backed GDI device context. The non-owning GDI bitmap handle shares the same top-down premultiplied BGRA layout, eliminating full-bitmap copies for text measurement and drawing. The image guards disposal, rotation and locking while the DC is active. Caller-owned and other pixel formats retain the existing conversion path.

For PNG output at or above 64 Mi pixels or one million pixels on either axis, the encoder converts premultiplied BGRA to straight RGBA and compresses scanlines in bounded 64 KiB buffers with the system zlib. It writes lossless PNG chunks with CRCs, sRGB and DPI metadata, and passes the compressed result to the existing atomic file writer. This avoids ImageIO's full-bitmap snapshot and its limits with very tall images. Ordinary images retain their existing ImageIO encoding.

Build 11 adds an editor-only scroll path. It keeps the already arranged chart and translates its existing pixel-space window rectangles, skipping nested canvases outside the viewport while retaining the original draw order. A canvas region revision, chart identity, background, margins and pending-redraw checks detect changed geometry or rendering state. Layout-only normal refreshes update the cached revision. Regular edits, zoom, function switches and invalidated views continue through the existing layout path. The scroll event uses the program viewport's coordinates and presents the resulting image through the original editor content event.

Build 12 stores absolute drawing rectangles during layout. Large canvases build a vertical interval index lazily, then query the current viewport and visit matching items in original draw order. Small canvases use a bounded direct scan. Index and ordering caches are invalidated when layout or the collection changes. The interpreter's current-statement auto-scroll uses the absolute bounds even when the statement is outside the viewport. The cached idle scroll path updates the image and scrollbar positions without repeating command-state refreshes. Native window presentation copies the existing opaque BGRA pixels into an independent IOSurface snapshot and assigns it to the Core Animation layer, retaining the CGImage path as a fallback if IOSurface creation fails.

Cocoa's precise vertical and horizontal scroll deltas retain fractional movement. Adjacent wheel messages with matching modifiers and direction can be combined, preserving their total distance. Ctrl/Command zoom retains its ordinary event handling. The editor handles horizontal wheel messages and the native Windows message layer forwards them to the parent as for vertical scrolling.

Build 13 replaces the measurement-only 1 × 1 bitmap and graphics context created by every `Vector.Canvas` with a per-thread scratch surface. The actual drawing context is allocated lazily or supplied by the existing painting path. Default canvas fonts are shared within the thread. `ChartMeasurements` caches the existing unbounded canvas and SmartString measurements separately, using the original `TextRenderer` overloads, font identity, and a bounded 4,096-entry cache in each mode. Measurements against another graphics context use the original path. This reduces native resources and repeated text layout during parsing, first render, refresh and execution without changing the existing diagram geometry or rendering scale.

Build 14 routes precise two-axis trackpad deltas to the editor together and coalesces queued pixel movements. Native magnification events are accumulated into zoom steps in the Cocoa event pump. `TrackpadInput` computes an approximate anchor in the chart viewport after each completed zoom step. The renderer retains the original font-based zoom and sharp diagram graphics. Ordinary wheel events and input in other windows retain their original routes.

Build 15 registers the chart rectangle and original font-size table with the native gesture handler. At the start of a pinch, it captures a single opaque IOSurface of the chart into a clipped Core Animation layer. Continuous magnification changes the layer transform around the initial gesture anchor; the normal managed zoom handler runs once at the closest existing font size when the gesture ends. The temporary layer is removed after the managed paint or on cancellation. Rectangular GDI+ image clips are intersected directly with the source image, preserving source row stride, and ARM64 SIMD copies opaque pixel groups and window snapshots.


## 7. Native macOS menu bar

The managed `native-menu/NativeMenus.cs` bridge reads the original editor's `MenuStrip` and publishes its hierarchy, labels, enabled and checked state, and shortcuts to Cocoa `NSMenu` objects. Length-prefixed UTF-16 labels preserve Unicode. Native clicks are queued for the editor's existing UI timer, which rechecks the item and its parent menus before invoking its usual `PerformClick` handler. Modal windows block editor commands. The native and classic menu layouts share the same managed items, including the layout toggle. The selection is persisted using the app's macOS preferences, and the editor relayouts immediately after a switch.

## 8. Responsive execution

`il/ExecutionSlices.cs` bounds the Full Speed loop using a 50 ms monotonic-clock deadline. The deadline starts after the execution prelude has refreshed controls and colors. When the program is still running and is not waiting for input, the editor schedules the next batch through its existing execution timer, from both Run and Continue (after console input). Pause, stop, breakpoint, input and error handling use the original state transitions. Variable Watch refreshes at the batch boundary; single-step and slower execution modes retain per-statement updates.

The original interpreter also calls `Application.DoEvents` after each internal operation. These nested message-loop calls are limited to one every 50 ms, so a long individual statement can still process UI events without nested Cocoa polling on each arithmetic or control-flow operation.

## 9. Keyboard input

Managed input messages carry a snapshot of Shift, Control/Command, Option and the native character captured at key-down. DAISY uses those values when WinForms retrieves or dispatches the message, even if Cocoa has already received the modifier release. Virtual letter keys follow the active keyboard layout. Native menu key equivalents use Cocoa; modal text fields and the classic menu use the existing WinForms commands. Non-managed DAISY programs retain their original key processing.

## 10. Printing and PDF

The managed patch clones each function through Flowgorithm’s own XML model before applying the existing chart styles and rendering SVG. Each function is fitted to the printable bounds of one page by an AppKit print view. SVG text lines have explicit baselines and font sizes matching the graphics DPI. The macOS print panel provides page ranges, printer selection, preview and PDF saving.

## 11. Distribution size

The AOT compiler roots the managed bridge and resolves the core runtime through normal dependencies. Removing its explicit whole-assembly root reduces the compiled program. Packaging strips local and debug symbols from the executable before ad-hoc signing. The unstripped `Flow` build artifact is retained for symbol lookup and has the same Mach-O UUID as the distribution binary.

## 12. Build cache

The Windows-layer cache includes source and header content, compiler version, SDK root, and deployment target. The patched managed assemblies participate in the NativeAOT cache key. Changed C/header input keys were verified, as were NativeAOT cache misses for changed assemblies and reuse after unchanged managed inputs. `ONLY_CACHE=1` is helpful for native-only relinking when the matching managed object already exists.
