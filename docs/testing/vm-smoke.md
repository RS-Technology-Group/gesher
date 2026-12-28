# Ubuntu 26.04 GNOME smoke test

Use a clean desktop VM with a dedicated Bluetooth adapter, an authorized test phone and synthetic data. Record the commit, package checksum and versions. Mark unavailable hardware checks separately.

## Installation

Copy all candidate files into an empty directory. Compare the package checksum with the CI result. For a signed release, [verify the signature](../../SECURITY.md#verifying-releases) before installing. Use unsigned candidates only in an isolated test environment.

```bash
sha256sum --check --strict SHA256SUMS && sudo apt install ./gesher_0.2.0_amd64.deb
```

Only if needed, run the optional BlueZ setup scripts. Pair again after changing ANCS settings.

```bash
sudo /usr/lib/gesher/scripts/configure-adapter-class.sh
sudo /usr/lib/gesher/scripts/configure-ancs-ble.sh
```

Start the user service and app.

```bash
systemctl --user daemon-reload
systemctl --user enable --now gesher.service
systemctl --user status gesher.service --no-pager
/usr/lib/gesher/Gesher.App
```

## Checklist

- [ ] Confirm the daemon responds to `busctl --user call dev.gesher.Daemon /dev/gesher/Session dev.gesher.Session1 GetState`. Keep the response private.
- [ ] Follow [first use](../first-use.md) and check all three iPhone permissions.
- [ ] Verify PBAP contact names and numbers, ANCS banners and incoming SMS or iMessage alerts.
- [ ] Send a test SMS to a controlled recipient and confirm delivery. Dial a test contact and answer an incoming call from a GNOME banner.
- [ ] Confirm notification clicks open the intended view. Check dismissal from the phone and preview settings per app.
- [ ] Close to tray, reopen, disconnect and reconnect. Check automatic reconnect after suspend and that manual disconnect stops retries.
- [ ] Complete [hardware and privacy checks](hardware-security-checklist.md) before forgetting the phone. Confirm Forget requires enrollment again.
- [ ] Remove with `sudo apt remove gesher`. User files under `~/.config/gesher` and `~/.local/share/gesher` may remain. Dispose of the test environment.
