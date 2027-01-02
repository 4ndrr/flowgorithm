"""Measure open and initial layout separately on identical synthetic files."""
import argparse
import os
from pathlib import Path
import re
import struct
import subprocess
import xml.etree.ElementTree as ET

from stress_test import chart


def run(engine, output, count, mixed, unique):
    topology = "mixed" if mixed else "linear"
    root = output.resolve() / f'{"unique-" if unique else ""}{topology}-{count}'
    root.mkdir(parents=True, exist_ok=True)
    content = chart(count, mixed)
    if unique:
        document = ET.fromstring(content)
        for index, assignment in enumerate(document.iter('assign')):
            if assignment.get('expression') == 'x + 1':
                assignment.set('expression', f'x + 1 + 0 * {index}')
        content = ET.tostring(document, encoding='unicode')
    (root / 'Somtest.fprg').write_text(content)
    (root / 'viewport.png').unlink(missing_ok=True)
    env = dict(os.environ, W64_ROOT=str(root), FLOW_STDERR='1', FLOW_UI_SCALE='2', FLOW_LOAD_BENCH='1')
    print(f'START {root.name}', flush=True)
    with (root / 'run.log').open('w') as log:
        result = subprocess.run(['/usr/bin/time', '-l', str(engine.resolve())], env=env,
                                stdout=log, stderr=subprocess.STDOUT, timeout=300)
    log = (root / 'run.log').read_text()
    result.check_returncode()
    assert 'True\nOpen milliseconds' in log and 'Load benchmark complete' in log, log
    opened = int(re.search(r'Open milliseconds\n(\d+)', log)[1])
    view = int(re.search(r'First viewport milliseconds\n(\d+)', log)[1])
    footprint = int(re.search(r'(\d+)\s+peak memory footprint', log)[1]) / 1024**2
    rss = int(re.search(r'(\d+)\s+maximum resident set size', log)[1]) / 1024**2
    header = (root / 'viewport.png').read_bytes()[:24]
    assert header[:8] == b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',header[16:24]) == (1001,801), header
    print(f'PASS {root.name}: open {opened} ms, initial viewport {view} ms, peak footprint {footprint:.1f} MiB, peak RSS {rss:.1f} MiB', flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('counts', type=int, nargs='+')
    parser.add_argument('--engine', type=Path, default=Path('engine/Test'))
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--mixed', action='store_true')
    parser.add_argument('--unique', action='store_true', help='use distinct assignment expressions')
    args = parser.parse_args()
    for count in args.counts:
        run(args.engine, args.output, count, args.mixed, args.unique)
