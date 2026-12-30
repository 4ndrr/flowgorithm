#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"

daisy_source="${DAISY_SOURCE:-$HOME/Library/Application Support/DAISY}"
flow_exe="${FLOW_EXE:-$daisy_source/Games/Flowgorithm/data/Flowgorithm.exe}"
[[ "$(uname -m)" == arm64 ]] || { echo "Apple Silicon ARM64 is required."; exit 1; }
[[ -f "$daisy_source/kit/tools/daisynet.py" && -x "$daisy_source/kit/net/bin/netfix" ]] || {
    echo "Install/run DAISY 1.3 first, then set DAISY_SOURCE to its data folder."
    exit 1
}
[[ -f "$flow_exe" ]] || { echo "Set FLOW_EXE to the original Flowgorithm 4.5 executable."; exit 1; }
expected_hash=0726a9b9169970a5951ebc06ef7f2da7c6f6214adf07c2fd0374490d14640a6f
actual_hash=$(shasum -a 256 "$flow_exe" | awk '{print $1}')
[[ "$actual_hash" == "$expected_hash" ]] || { echo "Flowgorithm.exe differs from the tested 4.5.0 executable (SHA-256 $actual_hash)."; exit 1; }
[[ ! -e DAISY && ! -e backup ]] || {
    echo "This folder already contains a build copy. Use a fresh checkout for preparation."
    exit 1
}
mkdir -p DAISY/Games/Flowgorithm/data DAISY/net backup/DAISY
cp -Rp "$daisy_source/kit" DAISY/
cp -Rp "$daisy_source/kit" backup/DAISY/
if [[ -d "$daisy_source/net" ]]; then
    cp -Rp "$daisy_source/net/." DAISY/net/
fi
cp "$flow_exe" DAISY/Games/Flowgorithm/data/Flowgorithm.exe

(cd DAISY && patch --dry-run -p1 < ../daisy.patch)
(cd DAISY && patch -p1 < ../daisy.patch)
echo "Prepared an isolated build copy. Run bash build.sh."
