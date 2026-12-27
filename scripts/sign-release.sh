#!/usr/bin/env bash
# Sign a reviewed candidate with a key already in your GnuPG keyring. Run locally, never in CI.
set -euo pipefail
if [[ $# -ne 2 ]]; then
  echo "usage: $0 <release-directory> <full-fingerprint>" >&2
  exit 2
fi
here="$(cd "$(dirname "$0")" && pwd)"
dir="$(realpath "$1")"
fingerprint="$(tr -d '[:space:]' <<< "$2" | tr '[:lower:]' '[:upper:]')"
[[ "${fingerprint}" =~ ^([0-9A-F]{40}|[0-9A-F]{64})$ ]] || { echo "error: use the full fingerprint" >&2; exit 2; }

(cd "${dir}" && sha256sum --check --strict SHA256SUMS)
if ! grep -qx 'Release-Checks: 1' "${dir}"/*_build.txt; then
  echo "error: this candidate was built without release checks" >&2
  exit 1
fi
rm -f "${dir}/SHA256SUMS.asc"
gpg --armor --detach-sign --local-user "${fingerprint}" --output "${dir}/SHA256SUMS.asc" "${dir}/SHA256SUMS"

public="$(mktemp)"
trap 'rm -f -- "${public}"' EXIT
gpg --armor --export "${fingerprint}" > "${public}"
if ! "${here}/verify-release.sh" "${dir}" "${public}" "${fingerprint}"; then
  rm -f "${dir}/SHA256SUMS.asc"
  exit 1
fi
