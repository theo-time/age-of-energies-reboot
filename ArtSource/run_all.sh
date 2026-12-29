#!/bin/bash
# Renders every sprite with 4 workers. SKIP=1 keeps the frames already there.
cd "$(dirname "$0")"; PY=${PY:-python}; mkdir -p "${ART_RAW:-/tmp/art/r}"
$PY batch.py --list | grep -E "${1:-.}" | xargs -P 4 -n 6 $PY batch.py > /tmp/art/run.log 2>&1
