#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
[[ "$(uname -m)" == arm64 ]] || { echo "Apple Silicon ARM64 is required."; exit 1; }
[[ -f DAISY/kit/w64/stockicon.h ]] || { echo "Run bash prepare.sh first."; exit 1; }
bash dot.sh build il --source "$PWD/il" -p:UseSharedCompilation=false
export FLOW_FIX="$PWD/il/bin/Debug/net7.0/il.dll"
export FLOW_MENU_SOURCE="$PWD/native-menu/NativeMenus.cs"
export FLOW_VIEWPORT_SOURCE="$PWD/native-menu/ViewportIndex.cs"
export FLOW_MEASURE_SOURCE="$PWD/native-menu/ChartMeasurements.cs"
export FLOW_TRACKPAD_SOURCE="$PWD/native-menu/TrackpadInput.cs"
sdk_version=$(dotnet --version)
sdk_folder=$(dotnet --list-sdks | awk -v version="$sdk_version" '$1 == version {sub(/^.*\[/, ""); sub(/\]$/, ""); print; exit}')
export FLOW_MENU_CSC="$sdk_folder/$sdk_version/Roslyn/bincore/csc.dll"
test -f "$FLOW_MENU_CSC"
export DAISY_BUILD_CACHE="$PWD/cache"
export CLANG_MODULE_CACHE_PATH="$PWD/modules"
export DOTNET_CLI_HOME="$PWD/localdot" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export DOTNET_PROCESSOR_COUNT="${DOTNET_PROCESSOR_COUNT:-3}"
export MACOSX_DEPLOYMENT_TARGET=13.0
# Invoke NativeAOT after netfix and compatibility patching; fetch pinned packages if needed.
(cd DAISY && python3 -Bu kit/tools/daisynet.py --kit net --exe Games/Flowgorithm/data/Flowgorithm.exe --arch arm64 --work ../obj --out ../Flow --fetch)
