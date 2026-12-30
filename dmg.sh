#!/bin/bash
set -euo pipefail

cd "$(dirname "$0")"
app="$(python3 -c 'import os,sys; print(os.path.abspath(sys.argv[1]))' "${1:-dist/Flowgorithm M1.app}")"
output="$(python3 -c 'import os,sys; print(os.path.abspath(sys.argv[1]))' "${2:-dist/Flowgorithm-M1-arm64.dmg}")"
dmg_python="${DMG_PYTHON:-python3}"

test -d "$app" && test "$(basename "$app")" = 'Flowgorithm M1.app'
test "$(lipo -archs "$app/Contents/MacOS/FlowgorithmARM")" = arm64
codesign --verify --strict "$app"
test ! -e "$output"
test ! -e "$output.sha256"
mkdir -p "$(dirname "$output")"
stage=$(mktemp -d)
mountpoint=""
cleanup() {
    if [[ -n "$mountpoint" ]]; then
        if ! hdiutil detach "$mountpoint"; then
            echo "Could not eject the test volume; temporary image kept in $stage" >&2
            return
        fi
    fi
    rm -rf "$stage"
}
trap cleanup EXIT

"$dmg_python" -m dmgbuild --version
swift installer/background.swift "$stage"
"$dmg_python" -m dmgbuild -s installer/settings.py \
    -D "app=$app" -D "background=$stage/background.png" \
    "Flowgorithm M1" "$stage/Flowgorithm-M1-arm64.dmg"
hdiutil verify "$stage/Flowgorithm-M1-arm64.dmg"
hdiutil attach -readonly -nobrowse -plist "$stage/Flowgorithm-M1-arm64.dmg" > "$stage/mount.plist"
mountpoint=$(python3 - "$stage/mount.plist" <<'PYTHON'
import plistlib
import sys

with open(sys.argv[1], "rb") as f:
    entities = plistlib.load(f)["system-entities"]
print(next(entity["mount-point"] for entity in entities if "mount-point" in entity))
PYTHON
)
mounted_app="$mountpoint/Flowgorithm M1.app"
test "$(readlink "$mountpoint/Applications")" = /Applications
codesign --verify --strict --verbose "$mounted_app"
test "$(lipo -archs "$mounted_app/Contents/MacOS/FlowgorithmARM")" = arm64
cmp "$app/Contents/MacOS/FlowgorithmARM" "$mounted_app/Contents/MacOS/FlowgorithmARM"
hdiutil detach "$mountpoint"
mountpoint=""
mv "$stage/Flowgorithm-M1-arm64.dmg" "$output"
(cd "$(dirname "$output")" && shasum -a 256 "$(basename "$output")" > "$(basename "$output").sha256")
echo "Built $output"
