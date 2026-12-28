# Releasing Gesher

Maintainer guide. Only the owner signs and publishes. CI builds unsigned candidates and never receives a private key.

## Release contents

| File | Purpose |
| --- | --- |
| `gesher_<version>_amd64.deb` | Package |
| `gesher_<version>_app.cdx.json`, `gesher_<version>_daemon.cdx.json` | CycloneDX inventories of NuGet dependencies |
| `gesher_<version>_build.txt` | Source commit and tool versions |
| `SHA256SUMS` | Checksums of the files above |
| `SHA256SUMS.asc` | Detached OpenPGP signature of the checksums |

The inventories do not cover Ubuntu packages such as GTK, BlueZ or the .NET runtime. Those come from the package dependencies.

## One-time key setup

1. On a trusted computer, create a signing key with a passphrase and an expiry date: `gpg --full-generate-key`. Use a project address, because the name and address become public.
2. Store an offline backup and the revocation certificate. Never add a private key to this repository, GitHub secrets or an issue.
3. Export only the public key to `packaging/release-key.asc`: `gpg --armor --export <fingerprint>`.
4. Publish the full fingerprint in `SECURITY.md` and in a second place that does not depend on GitHub, such as the maintainer's website.
5. Add the public key to the owner's GitHub account so signed tags show as verified.

## Prepare a candidate

1. Update the version in `Directory.Build.props`, `packaging/debian/changelog` and `CHANGELOG.md`. Merge with all checks passing.
2. Create and push a signed tag: `git tag -s v<version> -m "Gesher <version>"`, then check it with `git tag -v v<version>`.
3. Run the `release-candidate` workflow on that tag and download its artifact. GitHub only offers this workflow after it reaches the default branch.
4. Confirm that the commit in `gesher_<version>_build.txt` is the output of `git rev-parse v<version>^{commit}`.
5. Optional: run `scripts/build-release.sh` on that tag and compare `SHA256SUMS`. `global.json` pins the .NET SDK. Use matching packaging tools and a clean checkout with the same GitHub origin as CI. A local filesystem origin can omit Source Link metadata and change the DLLs, debug symbols and package checksum. Compare all files before signing. Keep the CI artifact and local output in separate directories.
6. Install and test that exact package before signing.

## Sign and publish

```bash
scripts/sign-release.sh <candidate-directory> <fingerprint>
scripts/verify-release.sh <candidate-directory> packaging/release-key.asc <fingerprint>
gh release create v<version> --verify-tag --draft --prerelease \
  --title "Gesher <version> (experimental)" --notes-file <notes> <candidate-directory>/*
```

Before 1.0, always mark the release as a pre-release. Review the draft, download its files and run `verify-release.sh` on them. Publish only after the owner approves.

## Upgrading from 0.1.0

The original unsigned package and its checksum were withdrawn. Leave the historical tag and release in place. Prepare 0.2.0 as a new experimental pre-release with its own signed tag after approval.

Test both a clean install and an upgrade in an isolated environment. Verify that the package manager recognizes the newer version, that registration and preferences survive, and that the daemon starts with its updated AppArmor profile. Do not use private copies of the withdrawn package as public test fixtures.

## Build provenance

`build.txt` states the commit. The signature shows that the owner approved those files. Neither proves where the package was built. GitHub artifact attestations can add that proof, but availability depends on repository visibility and plan. Reconsider them when the repository becomes public.

If a key is lost or exposed, publish its revocation certificate, remove the fingerprint from `SECURITY.md` and sign the current release with a new key.
