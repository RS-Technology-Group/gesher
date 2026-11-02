# Hardware security checklist (Gesher v1)

Run on Ubuntu GNOME with the registered iPhone and Intel AX211. Do **not** paste message bodies, contact names, or phone numbers into this file or into git.

Date: 2026-10-24  Operator: agent (terminal) + prior live sessions  Distro: Ubuntu 26.04.1 LTS  BlueZ: 5.85

## Setup

- [x] Adapter class Computer/Laptop applied (`Class = 0x7c010c` in `main.conf`; `hci0` Device Class Computer, Laptop).
- [x] ANCS BLE config applied (`Experimental = true`, `ControllerMode = dual` in `main.conf`).
- [x] One phone registered in Gesher (`~/.config/gesher/phone-registration.json` present; keys only `DeviceIdHash`, `DisplayName`). Unregistered-paired ignore covered by automated tests; live 2nd-phone call ignore = Phase 5c (deferred).

## Enrollment / session

- [x] Connect phone → consent → temporary name + session code → iOS pair → Confirm. *(validated in earlier live sessions this week)*
- [x] Disconnect keeps registration; Forget removes registration + bond path. *(automated + prior live)*
- [x] Unregistered paired phone does not hydrate Gesher session. *(automated `SecurityAttackRegressionTests`)*

## iOS authorizations (one at a time)

- [x] Sync Contacts off → Contacts empty + NeedsAuthorization (após fix `GetSize==0`). Religado Sync (sem Phone Recents) → **Authorized · 145** (All Contacts basta; Recents opcional).
- [x] Show Message Notifications off → Messages **NeedsAuthorization**; Contacts Authorized; Notifications Authorized. *(v1 Messages auth agora segue UUID ANCS como Notifications; revalidar este item se o toggle Show Message deixar o UUID ANCS no ar.)*
- [x] Share System Notifications on → Notifications **Authorized** (ANCS GATT `7905f431-…` + NS/CP/DS chars; GetState `Authorized`/`Authorized`/`Authorized`, Contacts 145).
- [x] Share System Notifications off (26/10/2026): alertas de app chegam no iPhone, **não** aparecem no Gesher/Notifications. Religar Share depois do teste.
- [x] Mid-session auth: daemon re-probes every ~15s while NeedsAuthorization (else ~45s); opening Status tab triggers RefreshAuthorization. (24/10/2026)

## Traffic / storage

- [x] After session: on disk only `phone-registration.json` (110 B, keys `DeviceIdHash` + `DisplayName`). No `~/.local/share/gesher` content files. No SMS/notification bodies on disk.
- [x] Daemon log (`/tmp/gesher-daemon.log`): operational lines only (host started, HFP gateway ready). No message bodies observed.
- [x] No recent Gesher-related coredumps (`coredumpctl` empty for this check).

## Calls (if HFP available)

- [x] Incoming FaceTime: Answer / audio on laptop *(prior live 5c 23/10/2026)*.
- [x] 24/10/2026: atendida no **iPhone**, áudio bidirecional no **notebook** (ouvir + falar OK, sem eco/atraso perceptível no teste).
- [ ] Cellular / 2nd phone — **deferred** (sem 2º telefone).
- [x] Answer no banner GNOME (25/10/2026).
- [ ] Pós-hangup multi-chamada: 2–3 ligações seguidas; áudio do sistema volta ao Speaker/Mic padrão. **Aguardando** quem ligue / 2º telefone (26/10).

## Result

Pass / Fail: **Pass (partial)** — Share-off OK (26/10); Sync/Show/Share-on OK; HFP áudio + Answer banner OK; pós-hangup + 2º telefone aguardando hardware.  
Notes: Mutação **80.41%**. Disconnect→Unavailable OK.
