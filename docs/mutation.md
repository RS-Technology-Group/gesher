# Mutation testing (Stryker.NET)

Scoped to Gesher.Core interpretadores + enrollment + registro 1:1 (`stryker-config.json`). Does **not** block every PR; run before release and periodically.

## Tool

```bash
dotnet tool install -g dotnet-stryker --version 5.0.0
# or: dotnet tool update -g dotnet-stryker --version 5.0.0
```

(Stryker 4.8.1 fails to analyze this .NET 10 solution.)

## Run

From repo root:

```bash
dotnet stryker --config-file stryker-config.json
```

HTML report: `StrykerOutput/**/reports/mutation-report.html`.

## Baseline (24/10/2026)

| Metric | Value |
| --- | --- |
| Score | **80.41%** (was 79.82% → 75.58% earlier same day) |
| Scope | mutate list in `stryker-config.json` (parsers + enrollment + registry) |
| Thresholds | high 80 / break 60 → run **meets high** |
| Report | `StrykerOutput/2026-10-24.14-08-23/reports/mutation-report.html` |

Per-file (tested mutants): `BMessageParser` **81.44%**, `AncsEventParser` **80.30%**, `VCardParser` **75.32%**, `EnrollmentMachine` 82.26%, `ExclusivePhoneRegistry` / `AncsCommands` 100%.

Next: optional VCard survivors; raise `break` toward 80 when the maintainer confirms release gate.

## CI

`.github/workflows/mutation.yml` — weekly + `workflow_dispatch`; uses Stryker 5.0.0.
