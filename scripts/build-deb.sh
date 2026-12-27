#!/usr/bin/env bash
# Set RELEASE_CHECKS=1 to require Lintian and a clean Git tree.
set -euo pipefail
umask 022

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PACKAGING="${ROOT}/packaging"
RELEASE_CHECKS="${RELEASE_CHECKS:-0}"
PROJECT_VERSION="$(sed -n 's/.*<Version>\([^<]*\)<\/Version>.*/\1/p' "${ROOT}/Directory.Build.props" | head -n1)"
VERSION="${VERSION:-${PROJECT_VERSION}}"
ARCH=amd64
OUT="${ROOT}/artifacts/deb"
STAGE="${OUT}/gesher_${VERSION}_${ARCH}"
DEB="${STAGE}.deb"
LIB="${STAGE}/usr/lib/gesher"
DOC="${STAGE}/usr/share/doc/gesher"

if [[ ! "${VERSION}" =~ ^[0-9][0-9A-Za-z.+~]*$ ]]; then
  echo "error: invalid package version" >&2
  exit 1
fi
if [[ "$(sed -n '1s/^gesher (\([^)]*\)).*/\1/p' "${PACKAGING}/debian/changelog")" != "${VERSION}" ]]; then
  echo "error: packaging/debian/changelog does not start with version ${VERSION}" >&2
  exit 1
fi
if [[ "${RELEASE_CHECKS}" = 1 ]]; then
  command -v lintian >/dev/null || { echo "error: lintian is required" >&2; exit 1; }
  test -z "$(git -C "${ROOT}" status --porcelain)" || { echo "error: Git tree is not clean" >&2; exit 1; }
fi

# Clamp package timestamps to the commit being built.
SOURCE_DATE_EPOCH="${SOURCE_DATE_EPOCH:-$(git -C "${ROOT}" log -1 --format=%ct)}"
export SOURCE_DATE_EPOCH

rm -rf "${STAGE}" "${DEB}"
mkdir -p "${STAGE}/DEBIAN" "${LIB}/scripts" "${STAGE}/usr/lib/systemd/user" "${DOC}"
PUBLISH="$(mktemp -d)"
trap 'rm -rf -- "${PUBLISH}"' EXIT

echo "Publishing framework-dependent binaries..."
dotnet restore "${ROOT}/Gesher.slnx" --locked-mode
for project in Daemon App; do
  dotnet publish "${ROOT}/src/Gesher.${project}/Gesher.${project}.csproj" \
    -c Release -r linux-x64 --self-contained false --no-restore \
    -p:ContinuousIntegrationBuild=true -o "${PUBLISH}/${project}"
done

# Both programs share one directory. Refuse to let one overwrite a different file.
while IFS= read -r -d '' file; do
  rel="${file#"${PUBLISH}/App/"}"
  if [[ -e "${PUBLISH}/Daemon/${rel}" ]] && ! cmp -s "${file}" "${PUBLISH}/Daemon/${rel}"; then
    echo "error: App and Daemon publish different versions of ${rel}" >&2
    exit 1
  fi
done < <(find "${PUBLISH}/App" -type f -print0)
cp -r "${PUBLISH}/Daemon/." "${PUBLISH}/App/." "${LIB}/"
rm -f "${LIB}/appsettings.Development.json" "${LIB}/packages.lock.json"

# Package repositories can leave execute bits on managed assemblies.
find "${LIB}" -type d -exec chmod 0755 {} +
find "${LIB}" -type f -exec chmod 0644 {} +
chmod 0755 "${LIB}/Gesher.Daemon" "${LIB}/Gesher.App"

for script in configure-ancs-ble advertise-ancs-solicit configure-adapter-class gesher-diagnose; do
  install -m 0755 "${ROOT}/scripts/${script}.sh" "${LIB}/scripts/${script}.sh"
done
for unit in gesher gesher-app; do
  sed -E 's#^(ExecStart|WorkingDirectory)=%h/\.local/share/gesher#\1=/usr/lib/gesher#' \
    "${PACKAGING}/systemd/${unit}.service" > "${STAGE}/usr/lib/systemd/user/${unit}.service"
done

install -D -m 0644 "${PACKAGING}/usr/share/dbus-1/services/dev.gesher.App.service" \
  "${STAGE}/usr/share/dbus-1/services/dev.gesher.App.service"
install -D -m 0644 "${PACKAGING}/usr/share/applications/dev.gesher.App.desktop" \
  "${STAGE}/usr/share/applications/dev.gesher.App.desktop"
install -D -m 0644 "${PACKAGING}/apparmor/gesher.daemon" "${STAGE}/etc/apparmor.d/gesher.daemon"
install -D -m 0644 "${PACKAGING}/apparmor/gesher.app" "${STAGE}/etc/apparmor.d/gesher.app"
(cd "${STAGE}" && find etc -type f -printf '/%p\n' | sort) > "${STAGE}/DEBIAN/conffiles"

# Icons are versioned. Run scripts/render-icons.py separately to regenerate them.
while IFS= read -r -d '' icon; do
  install -D -m 0644 "${icon}" "${STAGE}/usr/share/icons/${icon#"${PACKAGING}/icons/"}"
done < <(find "${PACKAGING}/icons" -type f \( -name '*.png' -o -name '*.svg' \) -print0)

cat "${PACKAGING}/debian/copyright" "${ROOT}/LICENSE" > "${DOC}/copyright"
gzip -9n < "${PACKAGING}/debian/changelog" > "${DOC}/changelog.gz"

# Stale build output can still embed the local checkout path.
if grep -rqaF "${ROOT}/" "${STAGE}"; then
  echo "error: package contains the local build path; clean bin/obj and retry" >&2
  exit 1
fi

# packaging/debian/control is the single source for package metadata.
SIZE_KB="$(du -sk --apparent-size "${STAGE}/usr" | cut -f1)"
{
  sed -n '/^Section:/p; /^Priority:/p; /^Maintainer:/p; /^Homepage:/p' "${PACKAGING}/debian/control"
  printf 'Version: %s\nInstalled-Size: %s\n' "${VERSION}" "${SIZE_KB}"
  sed -n '/^Package:/,$p' "${PACKAGING}/debian/control"
} > "${STAGE}/DEBIAN/control"
for script in postinst prerm postrm; do
  install -m 0755 "${PACKAGING}/debian/${script}" "${STAGE}/DEBIAN/${script}"
done

dpkg-deb --root-owner-group --build "${STAGE}" "${DEB}"
dpkg-deb --contents "${DEB}"

if command -v lintian >/dev/null; then
  lintian --fail-on error,warning "${DEB}"
else
  echo "warning: lintian not installed; package was not checked" >&2
fi
echo "Built ${DEB}"
