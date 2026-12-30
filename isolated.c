/* The icon unit test never enters the window, plug-in or file subsystems. */
#include <stdlib.h>
void *w64_plug_fb,*w64_plug_root,*w64_plug_seq;
int w64_plugin_mode;
void w64_caret_box(void){abort();}
void w64_client_size(void){abort();}
void w64_hpath(void){abort();}
void w64_screen_pixels(void){abort();}
void w64_top(void){abort();}
void w64_view(void){abort();}

int w64_ui_scale = 1;
