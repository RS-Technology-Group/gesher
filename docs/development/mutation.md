# Mutation testing (Stryker.NET)

Covers Gesher.Core parsers, enrollment and the single-phone registry. See `stryker-config.json` for the exact scope and thresholds.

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

## Latest CI result (28/12/2026)

Pull request #16 scored **80.60%** with the same scope: 295 mutants killed, 67 survived and no timeouts.

## CI

The [mutation workflow](../../.github/workflows/mutation.yml) runs Stryker 5.0.0 on pull requests, weekly and on manual dispatch.
