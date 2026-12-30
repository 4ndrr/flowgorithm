#include <assert.h>
#include "font.m"
int main(void){
    DaisyStockInfo s={.cbSize=sizeof s};
    const int ids[]={0,2,3,23,77,78,79,80,140};
    assert(w_shell32_SHGetStockIconInfo(0,0,NULL)==0x80070057u);
    s.cbSize=540;
    assert(w_shell32_SHGetStockIconInfo(78,256,&s)==0x80070057u);
    s.cbSize=544;
    assert(w_shell32_SHGetStockIconInfo(141,256,&s)==0x80070057u);
    for(int k=0;k<9;k++){
        int id=ids[k];
        assert(!w_shell32_SHGetStockIconInfo(id,0,&s) && s.iIcon==id && !s.hIcon);
        gobj *big=NULL,*small=NULL;
        assert(!w_shell32_SHDefExtractIconW(s.szPath,s.iIcon,0,&big,&small,48|(24<<16)));
        assert(big->w==48 && small->w==24 && small->px!=big->px);
        assert(w_user32_DestroyIcon(small));assert(w_user32_DestroyIcon(big));
        for(int i=0;i<2;i++){
            assert(!w_shell32_SHGetStockIconInfo(id,0x4100|i,&s) && s.iSysImageIndex==id && s.hIcon);
            gobj *ic=s.hIcon;
            assert(ic->kind==8 && ic->w==(i?16:32) && ic->px[ic->w*(ic->h/2)+ic->w/2]);
            uint8_t info[32];
            assert(w_user32_GetIconInfo(ic,info));
            gobj *mask,*color; memcpy(&mask,info+16,8);memcpy(&color,info+24,8);
            assert(mask->bpp==1 && color->bpp==32 && mask->w==ic->w);
            w_gdi32_DeleteObject(mask); w_gdi32_DeleteObject(color);
            gobj *cp=w_user32_CopyIcon(ic);
            assert(cp && cp!=ic && cp->px!=ic->px);
            assert(w_user32_DestroyIcon(ic));assert(!w_user32_DestroyIcon(ic));
            assert(w_user32_DestroyIcon(cp));
        }
    }
    puts("PASS: SHGetStockIconInfo / SHDefExtractIconW, 9 IDs, 4 sizes, invalid inputs, bitmap masks, independent CopyIcon, double destroy.");
}
