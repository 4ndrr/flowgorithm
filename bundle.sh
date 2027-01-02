#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
repo="$PWD"
destination="${FLOW_OUT:-$repo/dist}"
mkdir -p "$destination"
destination="$(cd "$destination" && pwd)"
stage=$(mktemp -d /private/tmp/FlowARM.XXXXXXXX)
trap 'rm -rf "$stage"' EXIT
app="$stage/Flowgorithm.app"
contents="$app/Contents"
mkdir -p "$contents/MacOS" "$contents/Resources/Licenses"
cp DAISY/Games/Flowgorithm/data/Flowgorithm.exe "$contents/Resources/"
cp Flow "$contents/MacOS/FlowgorithmARM"
xcrun strip -S -x "$contents/MacOS/FlowgorithmARM"
chmod 755 "$contents/MacOS/FlowgorithmARM"
cp -R licenses/. "$contents/Resources/Licenses/"
cp THIRD_PARTY_NOTICES.md "$contents/Resources/Licenses/"
if ! python3 -B DAISY/kit/tools/exeicon.py "$contents/Resources/Flowgorithm.exe" "$contents/Resources/AppIcon.icns"; then
    echo "Application icon unavailable; using the generic macOS icon."
fi
python3 - "$contents" <<'PY'
import os, plistlib, sys
d = dict(CFBundleExecutable="FlowgorithmARM", CFBundleIdentifier="local.flowgorithm.daisy.m1",
         CFBundleName="Flowgorithm", CFBundleDisplayName="Flowgorithm", CFBundlePackageType="APPL",
         CFBundleShortVersionString="4.5.0", CFBundleVersion="15", LSAppNapIsDisabled=True,
         LSMinimumSystemVersion="13.0", NSHighResolutionCapable=True,
         NSDisablePersistence=True, NSQuitAlwaysKeepsWindows=False)
document_type = "org.flowgorithm.fprg"
d["CFBundleDocumentTypes"] = [dict(CFBundleTypeName="Flowgorithm Document",
                                 CFBundleTypeRole="Editor",
                                 LSHandlerRank="Default",
                                 LSItemContentTypes=[document_type],
                                 CFBundleTypeExtensions=["fprg"])]
d["UTImportedTypeDeclarations"] = [dict(UTTypeIdentifier=document_type,
                                      UTTypeDescription="Flowgorithm Document",
                                      UTTypeConformsTo=["public.xml"],
                                      UTTypeTagSpecification={"public.filename-extension": ["fprg"]})]
if os.path.isfile(sys.argv[1] + "/Resources/AppIcon.icns"):
    d["CFBundleIconFile"] = "AppIcon"
    d["CFBundleDocumentTypes"][0]["CFBundleTypeIconFile"] = "AppIcon.icns"
with open(sys.argv[1] + "/Info.plist", "wb") as f:
    plistlib.dump(d, f)
PY
test "$(lipo -archs "$contents/MacOS/FlowgorithmARM")" = arm64
codesign --force --sign - "$app"
codesign --verify --strict --verbose "$app"
if [[ -e "$destination/Flowgorithm.app" ]]; then
    echo "An app already exists in $destination. Move it or set FLOW_OUT to a new folder."
    exit 1
fi
mv "$app" "$destination/"
echo "Built $destination/Flowgorithm.app"
