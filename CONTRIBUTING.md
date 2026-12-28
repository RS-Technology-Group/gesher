# Contributing

Gesher is pre-1.0. Prefer small, focused changes that match the existing layered architecture (`Core` → `Application` → `Bluetooth`/`Daemon`/`App`).

## Getting started

Read the [code of conduct](CODE_OF_CONDUCT.md). Follow the [build and test instructions](README.md#development) from the repository root. Use the SDK pinned in `global.json` and the .NET 10 runtime. For hardware work, follow the [test checklist](docs/testing/hardware-security-checklist.md) with synthetic data.

## Rules

- No `unsafe`, no shelling out from the daemon, no network use for product features.
- No real messages, contacts, phone numbers, or Bluetooth captures in the repository or issues — synthetic data only.
- Do not commit secrets or `~/.config/gesher` contents.
- UI strings: English source in catalogs; keep Portuguese in sync when you touch `Catalogs.cs` or `BannerText.cs`. Follow [the design system](docs/development/design-system.md).
- Tests: add a regression test for every bug fix in Core/Application when practical.

## Workflow

1. `dotnet test Gesher.slnx -c Release`
2. For parser/enrollment changes, consider `dotnet stryker --config-file stryker-config.json` (see `docs/development/mutation.md`).
3. Open a PR against `main` and fill in the template. Do not push to `main`. See [governance](docs/governance.md).

## Security

Report vulnerabilities privately per [SECURITY.md](SECURITY.md). Do not file public issues for exploitable findings.
