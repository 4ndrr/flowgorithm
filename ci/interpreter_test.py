"""Exercise combinations of language features through the same engine as the editor."""
import os
import re
import xml.etree.ElementTree as ET
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from large_test import ENGINE
from stress_test import program_signature

source = Path(__file__).with_name('features.fprg')
with tempfile.TemporaryDirectory(prefix='flow-ci-features-') as folder:
    root = Path(folder)
    shutil.copyfile(source, root / 'Somtest.fprg')
    env = dict(os.environ, W64_ROOT=folder, FLOW_STDERR='1', FLOW_UI_SCALE='2')
    result = subprocess.run([str(ENGINE)], env=env, capture_output=True, text=True, timeout=60)
    print(result.stdout, result.stderr, sep='')
    result.check_returncode()
    for operation in ('Open Somtest.fprg', 'Save Roundtrip.fprg', 'Open Roundtrip.fprg'):
        assert operation + '\nTrue' in result.stdout, operation
    assert 'Ended\nTrue\nOutput\nResult: 42\n' in result.stdout
    assert program_signature(source) == program_signature(root / 'Roundtrip.fprg')
    assert (root / 'Somtest.png').read_bytes().startswith(b'\x89PNG\r\n\x1a\n')
    print('PASS: functions, parameters, return values, arrays, while/do loops, conditional and string conversion')

    features = subprocess.run([str(ENGINE)], env=dict(env, FLOW_FEATURE_BENCH='1'),
                              capture_output=True, text=True, timeout=60)
    assert features.returncode == 0, features.stdout + features.stderr
    generated = re.search(r'BEGIN PYTHON\n(.*?)\nEND PYTHON', features.stdout, re.S)
    assert generated, features.stdout
    lines = generated.group(1).split('\n')
    assert len(lines) % 2 == 0
    script = root / 'generated.py'
    script.write_text('\n'.join('    ' * int(indent) + text
                               for indent, text in zip(lines[::2], lines[1::2])) + '\n')
    executed = subprocess.run([sys.executable, str(script)], capture_output=True, text=True, timeout=15)
    assert executed.returncode == 0, script.read_text() + executed.stderr
    assert executed.stdout.strip() == 'Result: 42', executed.stdout
    print('PASS: generated Python executes with the same result')
    pages = re.findall(r'BEGIN PRINT SVG\n(.*?)\nEND PRINT SVG', features.stdout, re.S)
    assert len(pages) == 2, features.stdout
    for page in pages:
        svg = ET.fromstring(page)
        assert svg.tag.endswith('svg') and len(svg) > 0
    print('PASS: two non-empty SVG function print pages')
    for expected in ('Step running\nTrue', 'Paused interpreter retained\nTrue', 'Stop ended\nTrue'):
        assert expected in features.stdout, features.stdout
    print('PASS: interpreter step, pause, resume and stop controls')
