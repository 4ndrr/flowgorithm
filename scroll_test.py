"""Measure viewport scrolling alone, with initial/middle/end PNG regression checks."""
import argparse
import os
from pathlib import Path
import re
import statistics
import subprocess
import struct

from stress_test import chart


def run(engine, output, count, mixed, timeout):
    root = output.resolve() / f'{"mixed" if mixed else "linear"}-{count}'
    root.mkdir(parents=True, exist_ok=True)
    (root / 'Somtest.fprg').write_text(chart(count, mixed))
    for name in ('initial', 'near-top', 'middle', 'bottom', 'return', 'before-refresh', 'after-refresh'):
        (root / (name + '.png')).unlink(missing_ok=True)
    print(f'START {root.name}', flush=True)
    env = dict(os.environ, W64_ROOT=str(root), FLOW_STDERR='1', FLOW_UI_SCALE='2', FLOW_SCROLL_BENCH='1')
    log_path = root / 'run.log'
    with log_path.open('w') as log:
        result = subprocess.run(['/usr/bin/time', '-l', str(engine.resolve())], env=env,
                                stdout=log, stderr=subprocess.STDOUT, timeout=timeout)
    log = log_path.read_text()
    result.check_returncode()
    assert 'Open Somtest.fprg\nTrue' in log and 'Scroll benchmark complete' in log, log
    frames = [int(value) for value in re.findall(r'Scroll frame \d+\n(\d+)\n', log)]
    assert len(frames) == 25, log
    for name in ('initial', 'near-top', 'middle', 'bottom', 'return'):
        with (root / (name + '.png')).open('rb') as image:
            header = image.read(24)
        assert header[:8] == b'\x89PNG\r\n\x1a\n', name
        assert struct.unpack('>II', header[16:24]) == (1001, 801), name
    assert (root / 'initial.png').read_bytes() == (root / 'return.png').read_bytes(), 'return differs'
    assert (root / 'initial.png').read_bytes() != (root / 'bottom.png').read_bytes(), 'bottom unchanged'
    if (root / 'before-refresh.png').exists():
        assert (root / 'before-refresh.png').read_bytes() == (root / 'after-refresh.png').read_bytes(), 'fast scroll differs from redraw'
        assert 'Hit test identical\nTrue' in log, log
    if 'Execution auto-scroll returned near start' in log:
        assert 'Execution auto-scroll returned near start\nTrue' in log, log
    memory = re.search(r'(\d+)\s+peak memory footprint', log)
    print(f'PASS {root.name}: median {statistics.median(frames)} ms, '
          f'p95 {sorted(frames)[23]} ms, max {max(frames)} ms, '\
          f'peak footprint {int(memory.group(1)) / 1024**2:.1f} MiB' if memory else str(frames), flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('counts', type=int, nargs='+')
    parser.add_argument('--engine', type=Path, default=Path('engine/Test'))
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--mixed', action='store_true')
    parser.add_argument('--timeout', type=int, default=200)
    args = parser.parse_args()
    for count in args.counts:
        run(args.engine, args.output, count, args.mixed, args.timeout)
