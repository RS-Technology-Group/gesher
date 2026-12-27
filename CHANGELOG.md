# Changelog

## Unreleased

- Replace device identifiers in examples and fixtures. Call diagnostics now require an explicit Bluetooth address.
- Remove generated coverage data from version control.
- Align locked restores with Linux publishing and enforce dependency, secret, coverage and mutation checks.
- Document temporary transfer files and diagnostic privacy limits.
- Build the Debian package reproducibly from locked dependencies and include license notices.
- Require clean Lintian results and test package install, upgrade and removal in CI.
- Restart enabled user services on upgrade and stop them on removal.
- Generate dependency inventories, checksums and build information with each release candidate. Add offline signing and verification.
- Pin the .NET 11 SDK for builds. Gesher still targets and runs on .NET 10.
- Tighten the daemon service, create its private directories on first start and correct its AppArmor profile. The profile stays in complain mode.

## 0.1.0

- Experimental Linux release for amd64.
