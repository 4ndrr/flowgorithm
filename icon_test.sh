#!/bin/bash
set -eu
cd "$(dirname "$0")"
clang -arch arm64 -O1 -DDAISY_MANAGED -Wno-everything -I DAISY/kit/w64 -I DAISY/kit -I DAISY/kit/runtime/arm64 icon_test.m -framework Cocoa -framework CoreText -framework QuartzCore -framework IOSurface isolated.c -o icon_test
./icon_test
