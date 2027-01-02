"""Launch an unmodified app through macOS and check two real rendered documents.

DAISY's existing W64_SHOT diagnostic snapshots its GDI window pixels. This
works without Screen Recording or Accessibility permissions. It verifies the
editor's content, not the physical display's refresh rate.
"""
import argparse
from pathlib import Path
import shutil
import signal
import subprocess
import time
import zlib
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from large_test import example


def app_pid(executable):
    running = subprocess.check_output(['ps', '-axo', 'pid=,command='], text=True)
    for line in running.splitlines():
        pid, command = line.strip().split(maxsplit=1)
        if command == str(executable) or command.startswith(str(executable) + ' '):
            return int(pid)
    return None


def viewport(output):
    # Ignore tiny dialog/tool surfaces and the toolbar, status bar and edges.
    candidates = []
    for size_file in output.glob('frame.*.size'):
        try:
            width, height = map(int, size_file.read_text().split())
            if width < 600 or height < 400:
                continue
            pixels = size_file.with_suffix('').read_bytes()
            if len(pixels) != 4 * width * height:
                continue
            yellow = 0
            fingerprint = 0
            for y in range(height // 5, height * 9 // 10, 4):
                row = pixels[(y * width + width // 4) * 4:(y * width + width * 3 // 4) * 4]
                fingerprint = zlib.crc32(row, fingerprint)
                for x in range(0, len(row) - 3, 16):
                    blue, green, red = row[x:x + 3]
                    yellow += red >= 200 and green >= 190 and red - blue >= 15 and green - blue >= 15
            candidates.append((width * height, yellow, fingerprint, size_file.with_suffix('')))
        except (OSError, ValueError):
            # The native renderer may be between writing pixels and dimensions.
            continue
    return max(candidates, key=lambda frame: frame[0], default=None)


def wait_for_document(executable, output, accept, timeout=90):
    deadline = time.monotonic() + timeout
    last = None
    while time.monotonic() < deadline:
        current = viewport(output)
        if current:
            last = current
            if accept(current) and app_pid(executable):
                # Require the content to still be present on the next sample.
                time.sleep(0.5)
                confirmed = viewport(output)
                if confirmed and accept(confirmed) and app_pid(executable):
                    return confirmed
        time.sleep(0.5)
    raise RuntimeError(f'Editor did not show the expected document in {timeout}s; last frame: {last}')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('app', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    app = args.app.resolve()
    executable = app / 'Contents/MacOS/FlowgorithmARM'
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    root = output / 'data'
    root.mkdir()
    shutil.copyfile(app / 'Contents/Resources/Flowgorithm.exe', root / 'Flowgorithm.exe')
    first = root / 'Initial document.fprg'
    second = root / 'Large chart é.fprg'
    # A small and a tall chart have distinct, deterministic visible content.
    first.write_text(example(2, True))
    second.write_text(example(1000, False))
    if app_pid(executable):
        raise RuntimeError('Test requires its own app instance')
    try:
        subprocess.run(['open', '-n', '-a', str(app), '--env', f'W64_ROOT={root}',
                        '--env', f'W64_SHOT={output / "frame"}', '--env', 'W64_SHOT_ALL=1',
                        '--env', 'FLOW_STDERR=1', '--env', 'FLOW_UI_SCALE=2',
                        '--stdout', str(output / 'stdout.log'), '--stderr', str(output / 'stderr.log'),
                        str(first)], check=True, timeout=20)
        initial = wait_for_document(executable, output, lambda frame: frame[1] >= 10)
        pid = app_pid(executable)
        print(f'PASS: launched through macOS with a document; {initial[:3]}', flush=True)
        shutil.copyfile(initial[3], output / 'initial.bgra')
        shutil.copyfile(str(initial[3]) + '.size', output / 'initial.size')
        # Send a genuine Launch Services open-document event to the running app.
        subprocess.run(['open', '-a', str(app), str(second)], check=True, timeout=20)
        final = wait_for_document(executable, output,
                                  lambda frame: frame[1] > initial[1] * 1.5 and frame[2] != initial[2])
        assert app_pid(executable) == pid, 'second document opened in another process'
        shutil.copyfile(final[3], output / 'second.bgra')
        shutil.copyfile(str(final[3]) + '.size', output / 'second.size')
        print(f'PASS: opened a Unicode filename in the same running editor; {final[:3]}', flush=True)
    finally:
        pid = app_pid(executable)
        if pid:
            # The test creates a dedicated copy of the app and changes no user files.
            import os
            os.kill(pid, signal.SIGTERM)
        if (output / 'stderr.log').exists():
            print((output / 'stderr.log').read_text(errors='replace')[-4000:])


if __name__ == '__main__':
    main()
