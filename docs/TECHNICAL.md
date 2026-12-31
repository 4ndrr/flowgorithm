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

The `System.Drawing.Image` managed wrapper accounts for native image storage of at least 256 KiB via `GC.AddMemoryPressure` and balances it with `GC.RemoveMemoryPressure` during disposal or finalization. Native text layout also releases temporary Cocoa objects promptly. The editor reuses the result of its chart-image lookup within a redraw, eliminating a duplicate layout call.

## 7. Native macOS menu bar

The managed `native-menu/NativeMenus.cs` bridge reads the original editor's `MenuStrip` and publishes its hierarchy, labels, enabled and checked state, and shortcuts to Cocoa `NSMenu` objects. Length-prefixed UTF-16 labels preserve Unicode. Native clicks are queued for the editor's existing UI timer, which rechecks the item and its parent menus before invoking its usual `PerformClick` handler. Modal windows block editor commands. The native and classic menu layouts share the same managed items, including the layout toggle. The selection is persisted using the app's macOS preferences, and the editor relayouts immediately after a switch.

## 8. Build cache

The Windows-layer cache includes source and header content, compiler version, SDK root, and deployment target. The patched managed assemblies participate in the NativeAOT cache key. Changed C/header input keys were verified, as were NativeAOT cache misses for changed assemblies and reuse after unchanged managed inputs. `ONLY_CACHE=1` is helpful for native-only relinking when the matching managed object already exists.
