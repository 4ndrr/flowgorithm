#include <assert.h>
#include "gdip.m"

extern void *w_gdi32_CreateCompatibleDC(void *);
extern void *w_gdi32_SelectObject(void *, void *);
extern int w_gdi32_DeleteDC(void *);
extern int w_gdi32_DeleteObject(void *);
extern int w_gdi32_SetBkMode(gdc *, int);
extern uint32_t w_gdi32_SetTextColor(gdc *, uint32_t);
extern uint32_t w_gdi32_SetPixel(gdc *, int, int, uint32_t);
extern int w_gdi32_TextOutW(gdc *, int, int, const uint16_t *, int);
extern int w_gdi32_BitBlt(gdc *, int, int, int, int, gdc *, int, int, uint32_t);

void *w64_native_fn(const char *dll, const char *name) {
    if (strcmp(dll, "gdi32.dll")) return NULL;
#define GDI(name_) if (!strcmp(name, #name_)) return w_gdi32_##name_
    GDI(CreateCompatibleDC);
    GDI(SelectObject);
    GDI(DeleteDC);
    GDI(DeleteObject);
#undef GDI
    return NULL;
}

int main(void) {
    @autoreleasepool {
        gimg *bitmap = NULL;
        gg *graphics = NULL;
        gdc *dc = NULL, *second = NULL;
        assert(w_gdiplus_GdipCreateBitmapFromScan0(96, 48, 0, FA, NULL, &bitmap) == Ok);
        assert(w_gdiplus_GdipBitmapSetPixel(bitmap, 0, 0, 0x80802010) == Ok);
        uint32_t original;
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 0, 0, &original) == Ok);
        assert(w_gdiplus_GdipGetImageGraphicsContext(bitmap, &graphics) == Ok);
        assert(w_gdiplus_GdipGetDC(graphics, &dc) == Ok);
        assert(w_gdiplus_GdipGetDC(graphics, &second) == ObjectBusy);
        w_gdi32_SetBkMode(dc, 1);
        w_gdi32_SetTextColor(dc, 0xffffff);
        const uint16_t label[] = {'T', 'e', 's', 't'};
        assert(w_gdi32_TextOutW(dc, 10, 10, label, 4));
        w_gdi32_SetPixel(dc, 5, 5, 0x0000ff);
        assert(w_gdi32_BitBlt(dc, 6, 5, 1, 1, dc, 5, 5, 0xcc0020));
        assert(w_gdiplus_GdipReleaseDC(graphics, dc) == Ok);
        uint32_t untouched, semi, red, copied;
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 95, 47, &untouched) == Ok);
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 0, 0, &semi) == Ok);
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 5, 5, &red) == Ok);
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 6, 5, &copied) == Ok);
        assert(untouched == 0 && semi == original && red == 0xffff0000 && copied == red);
        int covered = 0, antialiased = 0;
        for (int y = 10; y < 35; y++) for (int x = 10; x < 60; x++) {
            uint32_t color;
            assert(w_gdiplus_GdipBitmapGetPixel(bitmap, x, y, &color) == Ok);
            covered += (color >> 24) == 255;
            antialiased += (color >> 24) > 0 && (color >> 24) < 255;
        }
        assert(covered > 0 && antialiased > 0);
        assert(w_gdiplus_GdipDeleteGraphics(graphics) == Ok);
        assert(w_gdiplus_GdipDisposeImage(bitmap) == Ok);

        // A draw within a distant row band must retain the original coordinate
        // system and clip, while leaving all other pixels unmodified.
        assert(w_gdiplus_GdipCreateBitmapFromScan0(64, 4096, 0, FA, NULL, &bitmap) == Ok);
        assert(w_gdiplus_GdipGetImageGraphicsContext(bitmap, &graphics) == Ok);
        gbr *brush = NULL;
        assert(w_gdiplus_GdipCreateSolidFill(0xff336699, &brush) == Ok);
        assert(w_gdiplus_GdipSetClipRectI(graphics, 7, 3002, 10, 5, 0) == Ok);
        assert(w_gdiplus_GdipFillRectangleI(graphics, brush, 4, 3000, 20, 10) == Ok);
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 10, 3004, &red) == Ok && red == 0xff336699);
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 10, 2999, &untouched) == Ok && untouched == 0);
        assert(w_gdiplus_GdipBitmapGetPixel(bitmap, 20, 3004, &untouched) == Ok && untouched == 0);
        // A CGImage snapshot must live independently of the original bitmap.
        CGImageRef snapshot = cgimg_region(bitmap, 7, 3002, 10, 5, 0);
        assert(snapshot && CGImageGetWidth(snapshot) == 10 && CGImageGetHeight(snapshot) == 5);
        assert(w_gdiplus_GdipDeleteBrush(brush) == Ok);
        assert(w_gdiplus_GdipDeleteGraphics(graphics) == Ok);
        assert(w_gdiplus_GdipDisposeImage(bitmap) == Ok);
        CFDataRef snapshot_bytes = CGDataProviderCopyData(CGImageGetDataProvider(snapshot));
        assert(snapshot_bytes && CFDataGetLength(snapshot_bytes) == 10 * 5 * 4);
        const uint32_t *snapshot_pixels = (const uint32_t *)CFDataGetBytePtr(snapshot_bytes);
        assert(snapshot_pixels[2 * 10 + 3] == 0xff336699);
        CFRelease(snapshot_bytes);
        CGImageRelease(snapshot);

        // Direct premultiplied blending respects both clipping and alpha.
        dc = w_gdi32_CreateCompatibleDC(NULL);
        gobj *target = w64_new_bitmap(4, 1);
        assert(target && target->bits);
        w_gdi32_SelectObject(dc, target);
        target->alpha_dc = 1;
        uint32_t *dest = (uint32_t *)target->bits;
        for (int i = 0; i < 4; i++) dest[i] = 0xff0000ff;
        uint32_t colors[] = {0xffff0000, 0x80800000, 0, 0xffffffff};
        uint8_t mask[] = {255, 255, 255, 0};
        w64_argb_premultiplied(dc, 0, 0, 4, 1, colors, mask);
        assert(dest[0] == 0xffff0000 && dest[1] == 0xff80007f);
        assert(dest[2] == 0xff0000ff && dest[3] == 0xff0000ff);
        w_gdi32_DeleteDC(dc);
        w_gdi32_DeleteObject(target);

        // A full Retina-window clip should become one exact band, without
        // allocating or scanning millions of coverage pixels.
        greg *region = reg_rect(0, 0, 2520, 1920);
        reg_combine(region, reg_rect(32, 64, 2000, 1700), 1);
        CGRect exact;
        assert(reg_integer_rect(region, &exact));
        assert(CGRectEqualToRect(exact, CGRectMake(32, 64, 2000, 1700)));
        int count;
        int32_t *bands = reg_scans(region, &count);
        assert(count == 1 && bands && bands[0] == 32 && bands[1] == 64 &&
               bands[2] == 2032 && bands[3] == 1764);
        free(bands);
        uint8_t *coverage = reg_cov(region, 30, 62, 4, 4);
        assert(coverage && coverage[0] == 0 && coverage[9] == 0 && coverage[10] == 255);
        free(coverage);
        reg_free(region);

        // A region with a hole or fractional edges still uses general
        // geometry, preserving pixels and the set of rectangular bands.
        region = reg_rect(0, 0, 6, 6);
        reg_combine(region, reg_rect(2, 2, 2, 2), 4);
        assert(!reg_integer_rect(region, &exact));
        bands = reg_scans(region, &count);
        assert(count == 4);
        free(bands);
        coverage = reg_cov(region, 0, 0, 6, 6);
        assert(coverage[0] == 255 && coverage[2 * 6 + 2] == 0 && coverage[35] == 255);
        free(coverage);
        reg_free(region);
        region = reg_rect(.25f, .25f, 4, 4);
        assert(!reg_integer_rect(region, &exact));
        reg_free(region);

        w64_ui_scale = 2;
        dc = w_gdi32_CreateCompatibleDC(NULL);
        assert(w_gdiplus_GdipCreateFromHDC(dc, &graphics) == Ok);
        float dpi = 0;
        assert(w_gdiplus_GdipGetDpiX(graphics, &dpi) == Ok && dpi == 192);
        assert(w_gdiplus_GdipCreateBitmapFromGraphics(32, 32, graphics, &bitmap) == Ok);
        assert(w_gdiplus_GdipDeleteGraphics(graphics) == Ok);
        assert(w_gdiplus_GdipGetImageGraphicsContext(bitmap, &graphics) == Ok);
        assert(w_gdiplus_GdipGetDpiX(graphics, &dpi) == Ok && dpi == 192);
        assert(w_gdiplus_GdipDeleteGraphics(graphics) == Ok);
        assert(w_gdiplus_GdipDisposeImage(bitmap) == Ok);
        w_gdi32_DeleteDC(dc);
    }
    puts("PASS: GDI transparency, antialiased text, overlapping blit, HDC acquisition, clipped row-band rendering, independent image snapshots, direct alpha blending, rectangular region bounds and 192 DPI.");
}
