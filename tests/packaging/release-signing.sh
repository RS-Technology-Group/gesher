#!/usr/bin/env bash
# Exercise signing and verification with throwaway keys. Your GnuPG keyring is not used.
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
work="$(mktemp -d)"
export GNUPGHOME="${work}/keys"
mkdir -m 0700 "${GNUPGHOME}"
trap 'gpgconf --kill all 2>/dev/null || true; rm -rf -- "${work}"' EXIT

new_key() {
  gpg --batch --quiet --passphrase '' --quick-generate-key "$1" ed25519 sign "$2" 2>/dev/null
  gpg --batch --with-colons --list-keys "=$1" | awk -F: '$1 == "fpr" {print $10; exit}'
}
rejects() {
  local expected="$1"
  shift
  if "$@" > "${work}/out" 2>&1; then echo "FAIL: accepted: ${expected}" >&2; exit 1; fi
  grep -q "${expected}" "${work}/out" || { cat "${work}/out" >&2; exit 1; }
}
sign="${root}/scripts/sign-release.sh"
verify="${root}/scripts/verify-release.sh"
trusted="$(new_key 'Test release' 1d)"
other="$(new_key 'Test other' 1d)"
gpg --armor --export "${trusted}" > "${work}/trusted.asc"
gpg --armor --export "${trusted}" "${other}" > "${work}/both.asc"

mkdir "${work}/good"
echo package > "${work}/good/test.deb"
echo 'Release-Checks: 1' > "${work}/good/test_build.txt"
(cd "${work}/good" && sha256sum test.deb test_build.txt > SHA256SUMS)
"${sign}" "${work}/good" "${trusted}" > /dev/null
"${verify}" "${work}/good" "${work}/trusted.asc" "${trusted}" > /dev/null

cp -r "${work}/good" "${work}/bad"
echo changed > "${work}/bad/test.deb"
rejects 'test.deb: FAILED' "${verify}" "${work}/bad" "${work}/trusted.asc" "${trusted}"
(cd "${work}/bad" && sha256sum test.deb test_build.txt > SHA256SUMS)
rejects 'invalid signature' "${verify}" "${work}/bad" "${work}/trusted.asc" "${trusted}"
"${sign}" "${work}/bad" "${other}" > /dev/null
rejects 'invalid signature' "${verify}" "${work}/bad" "${work}/trusted.asc" "${trusted}"
rejects 'different key' "${verify}" "${work}/bad" "${work}/both.asc" "${trusted}"
rejects 'full fingerprint' "${verify}" "${work}/good" "${work}/trusted.asc" "${trusted: -16}"
touch "${work}/good/extra"
rejects 'contents differ' "${verify}" "${work}/good" "${work}/trusted.asc" "${trusted}"
rm "${work}/good/extra"
echo 'Release-Checks: 0' > "${work}/good/test_build.txt"
(cd "${work}/good" && sha256sum test.deb test_build.txt > SHA256SUMS)
rejects 'without release checks' "${sign}" "${work}/good" "${trusted}"

short="$(new_key 'Test expired' seconds=2)"
echo 'Release-Checks: 1' > "${work}/bad/test_build.txt"
(cd "${work}/bad" && sha256sum test.deb test_build.txt > SHA256SUMS)
"${sign}" "${work}/bad" "${short}" > /dev/null
gpg --armor --export "${short}" > "${work}/short.asc"
sleep 3
rejects 'expired or revoked' "${verify}" "${work}/bad" "${work}/short.asc" "${short}"
echo "Release signing checks passed"
