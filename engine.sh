#!/bin/bash
set -eu
cd "$(dirname "$0")"
mkdir -p engine
python3 mockpanel.py
clang -arch arm64 -O1 -DDAISY_MANAGED -Wno-everything -Werror=implicit-function-declaration -fno-strict-aliasing -I engine/w64 -I DAISY/kit/w64 -I DAISY/kit -I DAISY/kit/runtime/arm64 -c engine/w64/user32.m -o engine/testpanel.o
bash dot.sh build il --source "$PWD/il" -p:UseSharedCompilation=false
bash dot.sh il/bin/Debug/net7.0/il.dll obj/fixed/Flowgorithm.exe --engine engine/Flowgorithm.exe
sed -e 's@/obj/fixed/Flowgorithm.exe@/engine/Flowgorithm.exe@' -e 's@/obj/Flowgorithm.arm64.o@/engine/Flowgorithm.arm64.o@' -e 's@/obj/Flowgorithm.exports@/engine/Flowgorithm.exports@' obj/Flowgorithm.arm64.rsp > engine/test.rsp
DOTNET_PROCESSOR_COUNT=3 DAISY/net/runtime.osx-arm64*/8*/tools/ilc "@$PWD/engine/test.rsp" > engine/compile.log 2>&1
python3 -B - <<'PY'
import os,sys
sys.path.insert(0,"DAISY/kit/tools")
import daisynet
daisynet.local_entries(os.path.abspath("engine/Flowgorithm.arm64.o"),os.path.abspath("engine"),"arm64")
PY
sed -e 's@/obj/w64.arm64/user32_m.o@/engine/testpanel.o@' -e 's@/obj/Flowgorithm.arm64.entries.o@/engine/Flowgorithm.arm64.entries.o@' -e 's@/obj/Flowgorithm.exports@/engine/Flowgorithm.exports@' -e 's@/obj/libc_entries.arm64.o@/engine/libc_entries.arm64.o@' -e 's@-o ../Flow @-o ../engine/Test @' obj/link.arm64.sh > engine/link.sh
(cd DAISY && bash ../engine/link.sh)
cp Somtest.fprg engine/
