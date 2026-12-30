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
    puts("PASS: GDI transparency, antialiased text, overlapping blit, HDC acquisition, 192 DPI and compatible bitmap DPI.");
}
