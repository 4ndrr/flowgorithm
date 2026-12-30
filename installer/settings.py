"""Finder layout for the Flowgorithm drag-and-drop disk image."""
from pathlib import Path

app = Path(defines["app"])
files = [str(app)]
symlinks = {"Applications": "/Applications"}
format = "UDZO"
filesystem = "HFS+"
icon = str(app / "Contents" / "Resources" / "AppIcon.icns")
background = defines["background"]
window_rect = ((150, 150), (640, 400))
icon_locations = {"Flowgorithm M1.app": (160, 168), "Applications": (480, 168)}
icon_size = 112
text_size = 15
show_status_bar = False
show_sidebar = False
show_toolbar = False
default_view = "icon-view"
