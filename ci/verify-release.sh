#!/bin/bash
set -euo pipefail

# Check both public downloads, their integrity, their signature and the app's
# ARM64 executable. Keep an unpacked ZIP copy for the GUI and rebuild tests.
downloads="$(cd "$1" && pwd)"
app="$downloads/unpacked/Flowgorithm.app"
(cd "$downloads" && shasum -c Flowgorithm.dmg.sha256 && shasum -c Flowgorithm.zip.sha256)
mkdir "$downloads/unpacked"
ditto -x -k "$downloads/Flowgorithm.zip" "$downloads/unpacked"
hdiutil verify "$downloads/Flowgorithm.dmg"
mountpoint=$(mktemp -d "${TMPDIR:-/tmp}/flow-ci-mount.XXXXXXXX")
mounted=false
cleanup() {
    if $mounted; then hdiutil detach "$mountpoint"; fi
    rmdir "$mountpoint" 2>/dev/null || true
}
trap cleanup EXIT
hdiutil attach -readonly -nobrowse -mountpoint "$mountpoint" "$downloads/Flowgorithm.dmg"
mounted=true
for bundle in "$app" "$mountpoint/Flowgorithm.app"; do
    codesign --verify --strict --verbose "$bundle"
    test "$(lipo -archs "$bundle/Contents/MacOS/FlowgorithmARM")" = arm64
    python3 - "$bundle/Contents/Info.plist" <<'PY'
import plistlib, sys
with open(sys.argv[1], 'rb') as file:
    info = plistlib.load(file)
assert info['CFBundleName'] == 'Flowgorithm'
assert info['CFBundleExecutable'] == 'FlowgorithmARM'
assert info['NSHighResolutionCapable']
assert any('fprg' in kind.get('CFBundleTypeExtensions', [])
           for kind in info['CFBundleDocumentTypes'])
print('PASS: bundle metadata, Retina support and FPRG association')
PY
done
test "$(readlink "$mountpoint/Applications")" = /Applications
cmp "$app/Contents/MacOS/FlowgorithmARM" "$mountpoint/Flowgorithm.app/Contents/MacOS/FlowgorithmARM"
cmp "$app/Contents/Resources/Flowgorithm.exe" "$mountpoint/Flowgorithm.app/Contents/Resources/Flowgorithm.exe"
