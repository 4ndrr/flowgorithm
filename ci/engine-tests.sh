#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
results="${1:-dist/ci-results}"
mkdir -p "$results"
# Run the existing independent regressions, retaining a log for every test.
status=0
check() {
    local name="$1"; shift
    echo "::group::$name"
    if "$@" 2>&1 | tee "$results/$name.log"; then
        echo "PASS: $name"
    else
        echo "::error::$name failed"
        status=1
    fi
    echo '::endgroup::'
}
check icons bash icon_test.sh
check graphics bash graphics_test.sh
check cache-invalidation python3 -B cache_test.py
check cache-selftest python3 -B DAISY/kit/tools/buildcache.py --selftest
check roundtrip python3 -B validate.py
check xml-and-retina python3 -B large_test.py
check interpreter-features python3 -B ci/interpreter_test.py
check large-charts python3 -B stress_test.py 1000 10000 50000 --output "$results/stress" --timeout 300
# Hosted macOS runners can report higher RSS than a physical Mac. Keep the
# ordinary 2300 MiB guard and allow 3 GiB only for the 100,000-block case.
check extreme-chart python3 -B stress_test.py 100000 --output "$results/stress" --timeout 300 --memory-mib 3072
check conditional-charts python3 -B stress_test.py 10000 --mixed --output "$results/stress" --timeout 300
check png-export python3 -B stress_test.py 1000 10000 --export --output "$results/stress" --timeout 300
check mixed-png-export python3 -B stress_test.py 10000 --mixed --export --scale 1 --output "$results/stress" --timeout 300
check scrolling python3 -B scroll_test.py 1000 10000 50000 100000 --output "$results/scroll" --timeout 300
check mixed-scrolling python3 -B scroll_test.py 10000 --mixed --output "$results/scroll" --timeout 300
check loading python3 -B load_test.py 1000 10000 50000 100000 --output "$results/loading"
check mixed-loading python3 -B load_test.py 10000 --mixed --output "$results/loading"
check unique-loading python3 -B load_test.py 10000 --unique --output "$results/loading"
exit "$status"
