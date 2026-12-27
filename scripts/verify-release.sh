#!/usr/bin/env bash
# Verify a signed release directory against one trusted key.
set -euo pipefail
if [[ $# -ne 3 ]]; then
  echo "usage: $0 <release-directory> <public-key-file> <full-fingerprint>" >&2
  exit 2
fi
dir="$(realpath "$1")"
key="$(realpath "$2")"
fingerprint="$(tr -d '[:space:]' <<< "$3" | tr '[:lower:]' '[:upper:]')"
[[ "${fingerprint}" =~ ^([0-9A-F]{40}|[0-9A-F]{64})$ ]] || { echo "error: use the full fingerprint" >&2; exit 2; }

# Use a temporary keyring so unrelated keys cannot satisfy the check.
GNUPGHOME="$(mktemp -d)"
export GNUPGHOME
trap 'gpgconf --kill all 2>/dev/null || true; rm -rf -- "${GNUPGHOME}"' EXIT
gpg --batch --quiet --import "${key}"
if ! status="$(gpg --batch --status-fd 1 --verify "${dir}/SHA256SUMS.asc" "${dir}/SHA256SUMS" 2>/dev/null)"; then
  echo "error: invalid signature" >&2
  exit 1
fi
if grep -Eq '^\[GNUPG:\] (EXPKEYSIG|REVKEYSIG|EXPSIG)' <<< "${status}"; then
  echo "error: expired or revoked signature or key" >&2
  exit 1
fi
# The last VALIDSIG field is the primary key fingerprint.
if [[ "$(awk '$2 == "VALIDSIG" {print $NF}' <<< "${status}")" != "${fingerprint}" ]]; then
  echo "error: signed by a different key" >&2
  exit 1
fi

cd "${dir}"
sha256sum --check --strict SHA256SUMS
listed="$(sed 's/^[0-9a-f]*[ *]*//' SHA256SUMS | sort)"
present="$(find . -mindepth 1 -printf '%P\n' | grep -vxE 'SHA256SUMS(\.asc)?' | sort)"
if [[ "${listed}" != "${present}" ]]; then
  echo "error: directory contents differ from SHA256SUMS" >&2
  exit 1
fi
echo "Release verified"
