# Security policy

## Supported versions

Only the latest tagged release and `main` receive security fixes while Gesher is pre-1.0.

## Reporting a vulnerability

Do **not** open a public issue for security findings.

Use GitHub private vulnerability reporting when available, or email [security@rsouza.dev](mailto:security@rsouza.dev).

Please include:

- Affected version or commit
- Impact (what data or control is exposed)
- Steps to reproduce with **synthetic** data only (no real messages, contacts, or captures)

## Response targets (pre-1.0)

- Acknowledge: within 7 days
- Initial assessment: within 14 days
- Fix or risk acceptance for critical/high: before the next tagged release when feasible

## Scope

In scope: Gesher daemon, D-Bus session API, Bluetooth adapters used by Gesher, packaging scripts that run with elevated privileges (`configure-ancs-ble.sh`, adapter-class script), and the GTK app.

Out of scope: BlueZ/iOS bugs unrelated to Gesher, physical access to an unlocked session, and third-party apps talking to the same user D-Bus session (documented as a known trust boundary).

## Data handling

| What | Where | Lifetime | How to erase |
| --- | --- | --- | --- |
| Phone registration (`deviceId`, display name) | `~/.config/gesher` / `~/.local/share/gesher` | Until Forget phone or file delete | App **Forget phone**, or remove those directories |
| Enrollment recovery (ephemeral) | same data dir | Cleared after enroll/cancel/expire | Automatic |
| Notification app catalog (ids → labels) | data dir | Until deleted | Delete catalog file or data dir |
| Contacts, messages, notification bodies, call state | Session memory and private MAP/PBAP files on tmpfs | Temporary files are scoped to transfers | Disconnect to clear session memory. See cleanup limits below. |

Nothing is uploaded. There is no telemetry, crash reporter, or phone-home network use by Gesher itself.

## Transfer storage

MAP and PBAP pass filenames to the separate BlueZ OBEX process. The daemon requires a private Linux runtime directory and checks that its `gesher-obex` subdirectory uses tmpfs and mode 0700. Transfer files are created exclusively with mode 0600. An unavailable or unsuitable directory blocks transfers. The daemon never falls back to the host temporary directory. BlueZ must be able to use the same path as the daemon despite the service's private temporary namespace.

Closing the transfer handle requests deletion, including on cancellation. The supplied systemd user unit manages the runtime subdirectory and removes it on stop or restart. An unmanaged daemon crash can leave files until runtime cleanup. Swap, hibernation, desktop notification history and OS caches remain outside this guarantee. Other processes running as the same user can access these files.

## Service isolation

The service blocks IP networking and limits system calls. On default Ubuntu, systemd cannot hide the user's files from it, so the package includes an AppArmor profile that blocks the service from them. The profile of the app only logs. See [the hardening notes](packaging/systemd/SECURITY-NOTES.md).

## Trust boundary (session D-Bus)

Any process in the same user session can call `dev.gesher.Daemon` if it can talk to the session bus. Only run Gesher in a trusted desktop session. The registered phone limits the source of Bluetooth data. It does not authenticate the desktop client.

| Exposure | What a local process with session bus access can do |
| --- | --- |
| Reads | Request contacts, messages, notifications, registration state and call information. |
| Commands | Request SMS, dial, answer, reject, enrollment confirmation or removal subject to daemon state and phone permissions. |
| Broadcasts | Subscribe to message, notification, state and call signals without opening the GTK app. |

The daemon checks the user's primary graphical session in login1. It must be stable, active, unlocked and local, on Wayland or X11. It masks new previews and omits banner actions on timeout or uncertainty. On GNOME screen activation Gesher asks the notification server to close outstanding previews. This does not revoke bus access or guarantee removal from desktop history.

An isolated test with a second client confirmed that it can read the contact count and clear synthetic session data. Rejecting malformed calls does not authenticate a client.

A same-user UID check alone cannot distinguish desktop clients. Directed signals would reduce passive exposure but leave method calls accessible. Requiring user confirmation through a trusted interaction for sensitive commands needs separate design and usability review. Neither protection is currently enforced. The owner accepted this risk for the 0.1 series on 27 December 2026 and for the experimental 0.2.0 release on 28 December 2026. Local processes can read session data, and Gesher does not ask for confirmation before it sends an SMS or places a call for a local process.

## Release checks

Restore audits all dependencies at low severity and above. CI rejects any reported advisory, failed query or unexpected audit output. Gitleaks scans fetched history and the checkout. It does not detect every personal identifier.

The private repository previously rejected CodeQL uploads because code scanning was unavailable. CI runs C# analysis and checks the local SARIF for findings. Before release, verify successful analysis and upload with code scanning available, review alerts and record the result. Local checks alone do not clear this gate.

## Verifying releases

Releases are signed with this OpenPGP key, `Gesher Releases <infra@rsouza.dev>`, valid until 2028-12-26:

```text
BB1C D50D 2D0F 51F3 A705  9F3F 5611 7BC6 6E71 AD33
```

The original unsigned 0.1.0 package has been withdrawn. Do not trust a signature made with any other key.

For a signed release, download all of its files into an empty directory. Get the public key from `packaging/release-key.asc` and compare its fingerprint with the one above:

```bash
gpg --show-keys --with-fingerprint release-key.asc
gpg --import release-key.asc
gpg --verify SHA256SUMS.asc SHA256SUMS
sha256sum --check --strict SHA256SUMS
```

Install only if the signature is good, its primary key fingerprint matches and every checksum passes. GnuPG may warn that the key is not certified. The fingerprint comparison covers that. Repository users can run `scripts/verify-release.sh`, which performs these checks and rejects extra files.
