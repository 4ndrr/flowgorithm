"""Run synthetic Cocoa pinch phases and scroll/zoom messages on a real editor.
The probe is included only in an isolated QA link of the built ARM64 executable.
It verifies chart pixels and Core Animation state, not the physical refresh rate.
"""
import argparse
import os
from pathlib import Path
import shlex
import shutil
import subprocess
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from large_test import example


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    kit = root / 'DAISY/kit'
    source = (kit / 'w64/user32.m').read_text()
    declaration = 'static BOOL flow_is_editor(w64win *window);'
    pump = '    @autoreleasepool { autoclick(); mouse_watch();'
    insertion = 'static NSMenu *flow_menu_bar;'
    for marker in (declaration, pump, insertion):
        if source.count(marker) != 1:
            raise RuntimeError(f'Native trackpad test hook changed: {marker}')
    source = source.replace(declaration, declaration + '\nstatic void flow_trackpad_probe(void);')
    source = source.replace(pump, '    @autoreleasepool {\n#ifdef DAISY_MANAGED\n'
                            '        flow_trackpad_probe();\n#endif\n        autoclick(); mouse_watch();')
    source = source.replace(insertion, (root / 'ci/trackpad_probe.m').read_text() + '\n' + insertion)
    native = output / 'user32.m'
    native.write_text(source)
    obj = output / 'user32_m.o'
    env = os.environ.copy()
    env['MACOSX_DEPLOYMENT_TARGET'] = '13.0'
    subprocess.run(['clang', '-arch', 'arm64', '-O1', '-DDAISY_MANAGED',
                    '-Wno-everything', '-Werror=implicit-function-declaration', '-fno-strict-aliasing',
                    '-I', str(kit / 'w64'), '-I', str(kit), '-I', str(kit / 'runtime/arm64'),
                    '-c', str(native), '-o', str(obj)], env=env, check=True, timeout=120)
    link = shlex.split((root / 'obj/link.arm64.sh').read_text())
    executable = output / 'Flow-qa'
    link[link.index('-o') + 1] = str(executable)
    native_index = next(i for i, arg in enumerate(link) if arg.endswith('/w64.arm64/user32_m.o'))
    link[native_index] = str(obj)
    subprocess.run(link, cwd=root / 'DAISY', env=env, check=True, timeout=120)
    shutil.copyfile(root / 'DAISY/Games/Flowgorithm/data/Flowgorithm.exe', output / 'Flowgorithm.exe')
    chart = output / 'Trackpad.fprg'
    chart.write_text(example(1000, False))
    env.update(W64_ROOT=str(output), FLOW_STDERR='1', FLOW_UI_SCALE='2')
    with (output / 'trackpad.log').open('w') as log:
        proc = subprocess.Popen([str(executable), str(chart)], cwd=output, env=env,
                                stdout=log, stderr=subprocess.STDOUT)
        try:
            result = proc.wait(timeout=120)
        finally:
            if proc.poll() is None:
                proc.kill()
                proc.wait()
    report = (output / 'trackpad.log').read_text(errors='replace')
    print(report, end='')
    if result or 'PASS: trackpad integration' not in report:
        raise RuntimeError(f'Trackpad integration failed (exit {result})')


if __name__ == '__main__':
    main()
