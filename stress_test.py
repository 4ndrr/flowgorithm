"""Run isolated ARM64 engine stress cases, preserving fixtures and logs."""
import argparse
import os
from pathlib import Path
import re
import signal
import struct
import subprocess
import time
import xml.etree.ElementTree as ET

from large_test import ENGINE, example


def chart(count, mixed):
    root = ET.fromstring(example(count, False))
    if mixed:
        body = root.find('function/body')
        statements = list(body)
        for index, assignment in enumerate(statements[2:-1], start=2):
            if index % 10 == 0:
                branch = ET.Element('if', {'expression': 'x >= 0'})
                ET.SubElement(ET.SubElement(branch, 'then'), 'assign', assignment.attrib)
                ET.SubElement(ET.SubElement(branch, 'else'), 'assign', {'variable': 'x', 'expression': 'x - 1'})
                statements[index] = branch
        body[:] = statements
    for element in root.iter():
        if element.text and element.text.isspace():
            element.text = None
        if element.tail and element.tail.isspace():
            element.tail = None
    return ET.tostring(root, encoding='unicode')


def program_signature(path):
    def element_signature(element):
        return element.tag, element.attrib, tuple(element_signature(child) for child in element)

    return tuple(element_signature(function) for function in ET.parse(path).findall('function'))


def run_case(args, count):
    mode = 'export' if args.export else 'viewport'
    topology = 'mixed' if args.mixed else 'linear'
    folder = args.output.resolve() / f'{mode}-{topology}-{count}-{args.scale}x'
    folder.mkdir(parents=True, exist_ok=True)
    for filename in ('Roundtrip.fprg', 'Somtest.png', 'top.png', 'middle.png', 'bottom.png', 'return.png'):
        (folder / filename).unlink(missing_ok=True)
    source = folder / 'Somtest.fprg'
    source.write_text(chart(count, args.mixed))
    env = dict(os.environ, FLOW_STDERR='1', W64_ROOT=str(folder), FLOW_UI_SCALE=str(args.scale))
    if not args.export:
        env['FLOW_STRESS_VIEWPORT'] = '1'
    else:
        env.pop('FLOW_STRESS_VIEWPORT', None)
    print(f'START {folder.name}', flush=True)
    start = time.monotonic()
    peak = 0
    reason = ''
    with (folder / 'run.log').open('w') as log:
        process = subprocess.Popen(['/usr/bin/time', '-l', str(args.engine.resolve())], env=env, stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
        try:
            while process.poll() is None:
                children = subprocess.run(['pgrep', '-P', str(process.pid)], capture_output=True, text=True).stdout.split()
                if children:
                    rss = subprocess.run(['ps', '-o', 'rss=', '-p', children[0]], capture_output=True, text=True).stdout.strip()
                    if rss.isdigit():
                        peak = max(peak, int(rss))
                if peak > args.memory_mib * 1024 or time.monotonic() - start > args.timeout:
                    reason = 'memory guard' if peak > args.memory_mib * 1024 else 'timeout'
                    for child in children:
                        try:
                            os.kill(int(child), signal.SIGKILL)
                        except ProcessLookupError:
                            pass
                    if not children:
                        os.killpg(process.pid, signal.SIGKILL)
                    break
                time.sleep(0.25)
            code = process.wait(timeout=10)
        finally:
            if process.poll() is None:
                os.killpg(process.pid, signal.SIGKILL)
                process.wait()
    elapsed = time.monotonic() - start
    log = (folder / 'run.log').read_text(errors='replace')
    match = re.search(r'(\d+)\s+peak memory footprint', log)
    footprint = int(match.group(1)) / 1024**2 if match else None
    details = f'{elapsed:.2f}s, peak RSS {peak / 1024:.1f} MiB'
    if footprint is not None:
        details += f', peak physical footprint {footprint:.1f} MiB'
    try:
        assert not reason, reason
        assert code == 0, f'exit {code}'
        for operation in ('Open Somtest.fprg', 'Save Roundtrip.fprg', 'Open Roundtrip.fprg'):
            assert operation + '\nTrue' in log, operation
        assert f'Ended\nTrue\nOutput\n{count}\n' in log, 'execution/output'
        assert program_signature(source) == program_signature(folder / 'Roundtrip.fprg'), 'roundtrip XML'
        for name in (['Somtest'] if args.export else ['top', 'middle', 'bottom', 'return']):
            with (folder / f'{name}.png').open('rb') as image:
                header = image.read(24)
            assert header[:8] == b'\x89PNG\r\n\x1a\n', name
            width, height = struct.unpack('>II', header[16:24])
            assert width > 1 and height > 1, name
            if not args.export:
                assert 1000 <= width <= 2000 and 800 <= height <= 1600, (name, width, height)
            details += f', {name} {width}x{height}'
        if not args.export:
            assert (folder / 'top.png').read_bytes() == (folder / 'return.png').read_bytes(), 'scroll return changed image'
            assert (folder / 'top.png').read_bytes() != (folder / 'bottom.png').read_bytes(), 'scroll did not change image'
        print(f'PASS {folder.name}: {details}', flush=True)
        return True
    except (AssertionError, OSError, struct.error) as error:
        print(f'FAIL {folder.name}: {error}; {details}; {folder / "run.log"}', flush=True)
        return False


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('counts', type=int, nargs='+')
    parser.add_argument('--engine', type=Path, default=ENGINE)
    parser.add_argument('--output', type=Path, default=Path('dist/stress/cases'))
    parser.add_argument('--scale', type=int, choices=[1, 2], default=2)
    parser.add_argument('--export', action='store_true')
    parser.add_argument('--mixed', action='store_true')
    parser.add_argument('--timeout', type=int, default=180)
    parser.add_argument('--memory-mib', type=int, default=2300)
    args = parser.parse_args()
    if any(count < 20 or count > 900000 for count in args.counts):
        parser.error('counts must be between 20 and 900,000')
    if args.timeout <= 0 or args.memory_mib <= 0:
        parser.error('timeout and memory limit must be positive')
    for count in args.counts:
        if not run_case(args, count):
            raise SystemExit(1)
