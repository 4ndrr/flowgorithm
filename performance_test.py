"""Compare two instrumented ARM64 engine builds using identical Retina workloads."""
import argparse
import hashlib
import os
from pathlib import Path
import re
import statistics
import subprocess
import tempfile

from large_test import example, signature


def measure(executable, count):
    with tempfile.TemporaryDirectory(prefix="flow-performance-") as directory:
        root = Path(directory)
        source = root / "Somtest.fprg"
        source.write_text(example(count, False))
        run = subprocess.run(
            ["/usr/bin/time", "-l", str(executable)],
            env=dict(os.environ, W64_ROOT=directory, FLOW_UI_SCALE="2", FLOW_STDERR="1"),
            capture_output=True, text=True, timeout=60, check=True,
        )
        assert f"Ended\nTrue\nOutput\n{count}\n" in run.stdout, run.stdout
        assert signature(source) == signature(root / "Roundtrip.fprg")
        elapsed = float(re.search(r"([\d.]+) real", run.stderr)[1])
        peak = int(re.search(r"(\d+) +peak memory footprint", run.stderr)[1])
        digest = hashlib.sha256((root / "Somtest.png").read_bytes()).hexdigest()
        return elapsed, peak, digest


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("baseline", type=Path, help="Engine Test executable from build 4")
    parser.add_argument("candidate", type=Path, help="Engine Test executable from the current build")
    args = parser.parse_args()
    engines = [args.baseline.resolve(), args.candidate.resolve()]

    for count in (500, 3000):
        measurements = [[], []]
        for _ in range(3):
            for i, engine in enumerate(engines):
                measurements[i].append(measure(engine, count))
        hashes = {sample[2] for group in measurements for sample in group}
        assert len(hashes) == 1, "Rendered PNG output changed"
        print(f"{count} assignments (same PNG SHA-256 across builds)")
        for name, group in zip(("Baseline", "Candidate"), measurements):
            seconds = statistics.median(sample[0] for sample in group)
            peak_mb = statistics.median(sample[1] for sample in group) / 1e6
            print(f"  {name}: {seconds:.2f} s, {peak_mb:.1f} MB peak footprint")


if __name__ == "__main__":
    main()
