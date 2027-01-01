#!/bin/bash
set -eu
cd "$(dirname "$0")"
output=$(mktemp /private/tmp/flow-graphics-test.XXXXXXXX)
trap 'rm -f "$output"' EXIT
clang -arch arm64 -O1 -DDAISY_MANAGED -Wno-everything -I DAISY/kit/w64 -I DAISY/kit -I DAISY/kit/runtime/arm64 graphics_test.m DAISY/kit/w64/font.m isolated.c -framework Cocoa -framework CoreText -framework QuartzCore -framework IOSurface -framework ImageIO -lz -o "$output"
"$output"
