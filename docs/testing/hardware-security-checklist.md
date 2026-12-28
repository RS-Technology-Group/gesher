# Hardware security checklist

Use a dedicated test account, synthetic data and authorized devices. Record the commit, package checksum, OS, BlueZ, adapter model and iOS version. Mark each check passed, failed or unavailable. Keep device addresses, names, phone numbers and logs out of reports.

## Adapter discovery at startup

- [ ] Start Gesher with a single adapter that BlueZ lists as `hci1` and no `hci0`. Verify that the service stays running and the registered phone reconnects without pairing again.
- [ ] Confirm that new notifications arrive and that Contacts shows formatted phone numbers. Check audio separately.
- [ ] Start Gesher before an adapter is available. Attach the adapter and verify that the service becomes available without a manual restart.

## Pairing and permissions

- [ ] Verify the adapter class and BLE configuration. Record any optional setup scripts used.
- [ ] Follow [first use](../first-use.md). Confirm the pairing code on both devices. Cancel once and check that the enrollment window closes.
- [ ] Disconnect and reconnect. Registration should survive disconnect. Forgetting the phone should require enrollment again.
- [ ] Pair a second test phone and confirm its contacts, calls and notifications stay out of the registered session.
- [ ] Toggle **Sync Contacts**, **Show Message Notifications** and **Share System Notifications** separately. Check contacts, messaging and app alerts after each change. Restore permissions and verify recovery.

## Privacy and calls

- [ ] Follow [session privacy checks](post-session-inspection.md), including locked banners, transfer interruption and diagnostics.
- [ ] For a contact with several numbers, check that Call and Message use the chosen one.
- [ ] With test recipients only, check cellular and FaceTime calls separately. Answer on the phone and from the desktop in separate trials. Verify two-way audio.
- [ ] Make two or three consecutive test calls. Verify that the default speaker and microphone return after each hangup.
- [ ] Check that disconnect stops new alerts and call audio. Verify that manual disconnect, quit and forget stop automatic reconnection.
