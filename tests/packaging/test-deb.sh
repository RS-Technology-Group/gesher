#!/usr/bin/env bash
# Check a built package in a disposable container. The host is never modified.
set -euo pipefail
deb="$(realpath "${1:?usage: $0 path/to/gesher.deb}")"
here="$(cd "$(dirname "$0")" && pwd)"
docker build --quiet --tag gesher-package-test "${here}" >/dev/null
docker run --rm --network none \
  -v "${deb}:/input/gesher.deb:ro" -v "${here}/in-container.sh:/input/test.sh:ro" \
  gesher-package-test bash /input/test.sh
