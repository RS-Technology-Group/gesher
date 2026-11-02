# Contributing

Gesher is pre-1.0. Prefer small, focused changes that match the existing layered architecture (`Core` → `Application` → `Bluetooth`/`Daemon`/`App`).

## Rules

- No `unsafe`, no shelling out from the daemon, no network use for product features.
- No real messages, contacts, phone numbers, or Bluetooth captures in the repository or issues — synthetic data only.
- Do not commit secrets or `~/.config/gesher` contents.
- UI strings: English source in catalogs; keep Portuguese in sync when you touch `Catalogs.cs`.
- Tests: add a regression test for every bug fix in Core/Application when practical.

## Workflow

1. `dotnet test Gesher.slnx -c Release`
2. For parser/enrollment changes, consider `dotnet stryker -f stryker-config.json` (see `docs/mutation.md`).
3. Open a PR against `main` with a short “why” summary.

## Security

Report vulnerabilities privately per [SECURITY.md](SECURITY.md). Do not file public issues for exploitable findings.
