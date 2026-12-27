#!/usr/bin/env bash
# Build an unsigned release candidate in artifacts/release. Nothing is published.
# Set RELEASE_CHECKS=0 only for local trials without Lintian or with local changes.
set -euo pipefail
umask 022

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${ROOT}/artifacts/release"
CYCLONEDX_VERSION=5.4.0
export RELEASE_CHECKS="${RELEASE_CHECKS:-1}"
VERSION="$(sed -n 's/.*<Version>\([^<]*\)<\/Version>.*/\1/p' "${ROOT}/Directory.Build.props" | head -n1)"
COMMIT="$(git -C "${ROOT}" rev-parse HEAD)"
SOURCE_DATE_EPOCH="$(git -C "${ROOT}" log -1 --format=%ct)"
export VERSION SOURCE_DATE_EPOCH
NAME="gesher_${VERSION}"
WORK="$(mktemp -d)"
trap 'rm -rf -- "${WORK}"' EXIT

"${ROOT}/scripts/build-deb.sh"
rm -rf "${OUT}"
mkdir -p "${OUT}"
cp "${ROOT}/artifacts/deb/${NAME}_amd64.deb" "${OUT}/"
dpkg-deb -x "${OUT}/${NAME}_amd64.deb" "${WORK}/package"

# The SDK embeds the commit. A mismatch means stale build output was packaged.
for project in App Daemon; do
  if ! grep -qaF "${VERSION}+${COMMIT}" "${WORK}/package/usr/lib/gesher/Gesher.${project}.dll"; then
    echo "error: Gesher.${project}.dll was not built from ${COMMIT}" >&2
    exit 1
  fi
done

echo "Generating CycloneDX inventories..."
dotnet tool install CycloneDX --tool-path "${WORK}/tools" --version "${CYCLONEDX_VERSION}"
for project in App Daemon; do
  sbom="${OUT}/${NAME}_${project,,}.cdx.json"
  "${WORK}/tools/dotnet-CycloneDX" "${ROOT}/src/Gesher.${project}/Gesher.${project}.csproj" \
    --disable-package-restore --no-serial-number --output-format json \
    --set-name "Gesher.${project}" --set-version "${VERSION}" -o "${WORK}" -fn sbom.json
  jq --argjson epoch "${SOURCE_DATE_EPOCH}" '.metadata.timestamp = ($epoch | todate)' \
    "${WORK}/sbom.json" > "${sbom}"
  jq -e --arg version "${VERSION}" '
    .bomFormat == "CycloneDX" and .metadata.component.version == $version and
    (.components | length > 0) and
    all(.. | strings; test("/home/|file://|[[:alnum:]._-]+@[[:alpha:]]+\\.") | not)
  ' "${sbom}" > /dev/null || { echo "error: invalid inventory for ${project}" >&2; exit 1; }
done

# Every third-party assembly must be in an inventory, and the reverse.
# GirCore packages drop their prefix in the assembly name.
find "${WORK}/package/usr/lib/gesher" -name '*.dll' ! -name 'Gesher.*' -printf '%f\n' \
  | sed 's/\.dll$//' | tr '[:upper:]' '[:lower:]' | sort -u > "${WORK}/shipped"
jq -r '.components[].name' "${OUT}"/*.cdx.json \
  | tr '[:upper:]' '[:lower:]' | sed 's/^gircore\.//' | sort -u > "${WORK}/listed"
if ! diff -u "${WORK}/listed" "${WORK}/shipped"; then
  echo "error: inventories do not match the packaged assemblies" >&2
  exit 1
fi

cat > "${OUT}/${NAME}_build.txt" <<EOF
Package: gesher ${VERSION} amd64
Source: https://github.com/RS-Technology-Group/gesher
Commit: ${COMMIT}
Commit-Date: $(date -u -d "@${SOURCE_DATE_EPOCH}" +%Y-%m-%dT%H:%M:%SZ)
SDK: $(dotnet --version)
CycloneDX: ${CYCLONEDX_VERSION}
Release-Checks: ${RELEASE_CHECKS}
EOF
(cd "${OUT}" && sha256sum -- * > "${WORK}/SHA256SUMS" && mv "${WORK}/SHA256SUMS" SHA256SUMS && sha256sum --check --strict SHA256SUMS)
echo "Unsigned candidate ready in ${OUT}"
