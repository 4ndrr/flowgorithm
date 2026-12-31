import os
from pathlib import Path
import struct
import subprocess
import xml.etree.ElementTree as ET

src = Path("Somtest.fprg")
out = Path("engine/Roundtrip.fprg")
assert not out.exists(), "Use a clean engine test directory"
env = dict(os.environ, FLOW_STDERR="1", W64_ROOT=str(Path("engine").resolve()))
run = subprocess.run(["engine/Test"], env=env, stdout=subprocess.PIPE,
                     stderr=subprocess.STDOUT, timeout=25, text=True)
print(run.stdout)
run.check_returncode()
for expected in (
    "Open Somtest.fprg\nTrue",
    "Save Roundtrip.fprg\nTrue",
    "Open Roundtrip.fprg\nTrue",
    "Ended\nTrue\nOutput\n15",
    "ProcessFileNames\nTrue\nC:\\daisy\\Somtest.fprg",
    "ProcessDottedSaveName\nTrue\nC:\\daisy\\Folder.with.dot\\New file.fprg",
    "OpenFileDialog\nTrue\nC:\\daisy\\Somtest.fprg",
    "SaveFileDialog\nTrue\nC:\\daisy\\Nieuw.fprg",
):
    assert expected in run.stdout, expected

def signature(path):
    body = ET.parse(path).find("function/body")
    return [(e.tag, {k: v.strip() for k, v in e.attrib.items() if v}) for e in body.iter()]

assert signature(src) == signature(out), "Flowchart XML differs after saving and reopening"
png = Path("engine/Somtest.png").read_bytes()
assert png.startswith(b"\x89PNG\r\n\x1a\n")
width, height = struct.unpack(">II", png[16:24])
assert width > 1 and height > 1
print(f"PASS: roundtrip, execution, filename handling, dialog callbacks, {width} x {height} PNG")
