# Building from source

The Git history contains the compatibility patches and build tooling. The original Windows executable and DAISY binaries are not vendored in the repository. The public prebuilt download is the Release asset.

For developers who want to reproduce the conversion:

## Prerequisites

- Apple Silicon Mac with Apple's Command Line Tools installed.
- Python 3 and the ARM64 .NET SDK 7.0.317 (used for the Mono.Cecil patch utility in `il/`). The NativeAOT compiler and runtime used for the app are .NET 8.0.34.
- A [DAISY 1.3](https://github.com/nullmoth/daisy/releases/tag/v1.3) installation with its kit initialized. The testing baseline used the installed kit. DAISY downloads pinned NativeAOT packages from NuGet when necessary.
- The [Flowgorithm 4.5 executable-only package](http://www.flowgorithm.org/download/). Use your own lawful copy and review the upstream EULA.
- Several GB of free disk space.

## Build commands

```bash
git clone https://github.com/4ndrr/flowgorithm-m1.git
cd flowgorithm-m1

# Only needed if your DAISY data and Flowgorithm executable are elsewhere:
# export DAISY_SOURCE="$HOME/Library/Application Support/DAISY"
# export FLOW_EXE="/path/to/Flowgorithm.exe"

bash prepare.sh
bash build.sh
bash bundle.sh
```

`prepare.sh` copies the kit and original executable into the checkout, makes a backup of the kit and applies the patch. It verifies the original executable against the tested SHA-256. It does not modify the installed DAISY application or data.

`build.sh` builds the managed patch helper, runs DAISY's compiler with `--arch arm64` and stores temporary objects and cache data in the checkout. The build downloads missing runtime packages via DAISY's pinned-hash fetcher. A first build can take several minutes.

`bundle.sh` creates `dist/Flowgorithm M1.app`, includes license notices, strips local/debug symbols from the distribution executable, signs it ad hoc, and checks its architecture and signature. The original unstripped `Flow` artifact remains in the checkout for diagnostics. For subsequent packaging runs, move the existing bundle elsewhere or set `FLOW_OUT` to a new directory.

## Build the DMG installer

After building the app using `bundle.sh`, install the packaging-only dependency in a local virtual environment and create the image:

```bash
python3 -m venv dist/dmg-venv
dist/dmg-venv/bin/python -m pip install dmgbuild==2.0.0
DMG_PYTHON="$PWD/dist/dmg-venv/bin/python" bash dmg.sh
```

This recipe was tested on macOS 27.3. It creates a compressed read-only DMG with a Retina-ready drag-and-drop layout and an Applications shortcut. The script mounts the finished image, verifies its app signature and ARM64 executable, compares the executable with the source app, ejects the image and writes its SHA-256 checksum. You may pass an alternate app path and output path to `dmg.sh`. The app uses its existing ad-hoc signature.

> The tested combination is pinned to DAISY 1.3 and Flowgorithm 4.5.0. A newer DAISY release may change the patch targets. The patch checks must succeed before the build can proceed.

To verify a build, see [Automated tests](TESTING.md#automated-tests).

## Project structure

- `daisy.patch` — DAISY Win32, graphics, file dialog, managed launcher and cache changes.
- `dmg.sh` / `installer/` — reproducible macOS drag-and-drop DMG packaging and layout.
- `il/` — managed compatibility patch and separate test harness.
- `native-menu/` — managed bridge compiled against the pinned .NET runtime and Windows Forms assemblies.
- `graphics_test.sh` / `graphics_test.m` — isolated native tests for transparent drawing, bitmap copies and display DPI.
- `prepare.sh`, `build.sh`, `bundle.sh` — local, isolated build workflow.
- `icon_test.sh`, `cache_test.py`, `engine.sh`, `validate.py` — regression tests.
- `Somtest.fprg` — small flowchart with a known result.
- `licenses/` and `THIRD_PARTY_NOTICES.md` — component license information.
