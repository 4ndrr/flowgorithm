"""Regression tests for the XML EOF hang and large flowcharts (run after engine.sh)."""
import os
from pathlib import Path
import struct
import subprocess
import tempfile
import xml.etree.ElementTree as ET

ENGINE = Path("engine/Test").resolve()
EXAMPLE = Path("Somtest.fprg").read_text()


def signature(path):
    body = ET.parse(path).find("function/body")
    return [(e.tag, e.attrib) for e in body.iter()]


def example(count, trailing_newline):
    start = EXAMPLE.index("            <declare")
    end = EXAMPLE.index("        </body>")
    body = (
        '            <declare name="x" type="Integer" array="False" size=""/>\n'
        '            <assign variable="x" expression="0"/>\n'
        + '            <assign variable="x" expression="x + 1"/>\n' * count
        + '            <output expression="x" newline="True"/>\n'
    )
    text = EXAMPLE[:start] + body + EXAMPLE[end:]
    return text if trailing_newline else text.rstrip("\r\n")


def check(count, trailing_newline, scale, compact=False):
    with tempfile.TemporaryDirectory(prefix="flow-large-test-") as work:
        root = Path(work)
        source = root / "Somtest.fprg"
        text = example(count, trailing_newline)
        if compact:
            root_node = ET.fromstring(text)
            for element in root_node.iter():
                if element.text and element.text.isspace():
                    element.text = None
                if element.tail and element.tail.isspace():
                    element.tail = None
            text = ET.tostring(root_node, encoding="unicode")
            if trailing_newline:
                text += "\n"
        source.write_text(text)
        env = dict(os.environ, FLOW_STDERR="1", W64_ROOT=work, FLOW_UI_SCALE=str(scale))
        run = subprocess.run(
            [str(ENGINE)], env=env, stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT, text=True, timeout=60,
        )
        run.check_returncode()
        assert "Open Somtest.fprg\nTrue" in run.stdout, run.stdout
        assert "Save Roundtrip.fprg\nTrue" in run.stdout, run.stdout
        assert "Open Roundtrip.fprg\nTrue" in run.stdout, run.stdout
        assert f"Ended\nTrue\nOutput\n{count}\n" in run.stdout, run.stdout
        assert signature(source) == signature(root / "Roundtrip.fprg")
        png = (root / "Somtest.png").read_bytes()
        assert png[:8] == b"\x89PNG\r\n\x1a\n"
        width, height = struct.unpack(">II", png[16:24])
        assert width > 1 and height > 1
        print(f"PASS: {count} assignments, trailing newline={trailing_newline}, "
              f"compact={compact}, {scale}x DPI, {width} x {height} PNG")


if __name__ == "__main__":
    for scale in (1, 2):
        check(50, True, scale)
        check(50, False, scale)
        check(500, False, scale)
        check(500, False, scale, compact=True)
