# Session privacy checks

Use an isolated test account and synthetic data only. Run hardware steps only after separate approval. Record pass, fail or unavailable and the software versions. Never save raw device addresses, logs, messages or screenshots.

## Transfer storage

1. Use the updated systemd user unit and test phone. Confirm the daemon and obexd can access the same runtime directory despite PrivateTmp.
2. Check the filesystem and permissions during a synthetic transfer. Expect tmpfs, directory mode 700 and file mode 600. Print only modes and counts.
3. Exercise PBAP, outgoing MAP and incoming MAP where supported. Confirm the synthetic data reaches the intended test endpoint. ANCS alerts alone do not validate MAP.
4. Repeat after cancellation, a failed transfer and a controlled service restart. After each transfer expect zero files. After stop the managed directory may be absent. Test abrupt termination only in a disposable environment.
5. Check the test account's Gesher configuration, data and journal for synthetic markers without displaying matching lines. Record only match counts. Missing tools, permission errors or unavailable paths are inconclusive.

```bash
set -euo pipefail
dir="${XDG_RUNTIME_DIR:?}/gesher-obex"
stat -fc %T "$dir"
stat -c %a "$dir"
find "$dir" -maxdepth 1 -type f -printf '%m\n' | sort | uniq -c
find "$dir" -maxdepth 1 -type f -printf . | wc -c
```

## Desktop and diagnostics

- Send synthetic app and call alerts to the test desktop. Verify previews when unlocked and a local session is positively identified. Check masking when locked, inactive or unresolved.
- Lock with an existing preview open. Check banners and history separately. Verify no caller, message content or actionable call controls appear on new locked banners. GNOME can hide details on its own, so a locked screen alone does not prove masking by Gesher. After unlocking, check in the notification list that alerts received while locked say only "New notification" (Portuguese: "Nova notificação"). Unlock and repeat.
- Confirm the synthetic support report omits identifiers. Run `bash tests/scripts/diagnostic-privacy.sh` for the isolated script regression.
- Record any remaining same-user risks separately. This check cannot certify absence of content from swap or hibernation.

The previous host inspection on 2026-10-24 predates these changes. It does not validate this procedure.
