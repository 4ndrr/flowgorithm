"""Exercise combinations of language features through the same engine as the editor."""
import os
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
