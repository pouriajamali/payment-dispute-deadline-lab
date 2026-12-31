# Dispute Deadline Replay

Maintained by [Pouria Jamali](https://github.com/pouriajamali) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

A **C# / .NET 10 lab for payment dispute operations**. Replay a case as an operator saw it at any UTC instant and inspect the evidence behind the next action. In the reference case, a trusted receipt proves the defense was submitted at 11:59 UTC, before the 12:00 cutoff. The confirmation arrives at 12:03. A rule based only on when the confirmation arrived would mark the defense late.

[Download the portfolio demo](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.3.0/portfolio-demo.html) · [Single-case HTML demo](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.2.0/dispute-demo.html) · [Latest tested release](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/latest) · [Run locally](#quickstart)

[![Case DISPUTE-042 in UTC. Defense submitted at 11:59, before the 12:00 case cutoff. Confirmation received late at 12:03.](docs/deadline-timeline.png)](docs/preview.png)

Open either downloaded HTML file in your browser. In the portfolio demo, select a case to inspect its state. In the single-case demo, select an as-of time or event to see when evidence became visible. [View the full demo screenshot](docs/preview.png).

## What the replay shows

| As of UTC | What the operator sees |
| --- | --- |
| 12:03 | The defense was submitted on time. The confirmation arrived late. |
| 12:14 → 12:15 | A provisional reversal brings observed net movement to zero. A retry is visible in the timeline and leaves the queue and balance unchanged. |
| 12:21 | A second chargeback creates a reconciliation task tied to `evt-second`. Observed net movement is **−12,900 EUR minor units**. |

The cutoff comes from the case contract and is inclusive. The defense window stays open through the cutoff while neither a receipt nor a confirmation is visible. Insufficient submission proof requires review once the cutoff passes or a receipt or confirmation becomes visible. The replay reports the defense window, the operations queue, and observed financial movement separately.

## Compare cases in one queue

Portfolio replay groups evidence by case and ranks live work by cutoff, action priority and ordinal case ID. The fixture uses four currencies and includes cases with the same cutoff and delivery IDs. A delayed receipt changes its own case, and a visible closure removes that case's tasks.

~~~mermaid
flowchart LR
    A["Case A · EUR"] --> D["Replay events within each case"]
    B["Case B · USD"] --> D
    C["Cases C and D · JPY and GBP"] --> D
    D --> E["Remove tasks for closed cases"]
    E --> F["Rank by cutoff, action, case ID"]
~~~

## Quickstart

From the [v1.3.0 source ZIP](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.3.0/payment-dispute-deadline-lab-v1.3.0-source.zip) or the repository root, use the .NET 10 SDK. `global.json` selects SDK 10.0.303 or a later patch in that feature band.

```shell
dotnet run --project tests/Checks.csproj -- fixtures
dotnet run --project src/DisputeLab.csproj -- replay fixtures/reference.json --as-of 2026-10-15T12:21:00Z --walkthrough --html dispute-demo.html
```

The first command runs the regression checks and the portfolio acceptance checks. For the ranked case queue and its offline HTML view, run

~~~shell
dotnet run --project src/DisputeLab.csproj -- replay-portfolio fixtures/portfolio.json --as-of 2026-10-15T12:00:05Z --html portfolio-demo.html
~~~

[Portfolio input and upgrade guide](docs/portfolio-replay.md) · [Expected snapshots](fixtures/portfolio.expected.json) · [Release checksums](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.3.0/SHA256SUMS.txt)

The single-case command prints the JSON used by `dispute-demo.html`. At the requested time, expect `SUBMITTED_ON_TIME`, `RECEIVED_LATE`, `RECONCILE_SECOND_CHARGEBACK` and `SECOND_CHARGEBACK`. Omit `--walkthrough` to emit a single state. The replay command exits with `0` on success and reports input or argument errors on standard error with exit code `2`.

[Reference fixture](fixtures/reference.json) · [Independent expected output](fixtures/reference.expected.json) · [Snapshot expectations](fixtures/replay.expected.json) · [Executable checks](tests/Program.cs)

[Replay contract](docs/0001-replay-contract.md) · [Historical replay and operations queue](docs/0002-as-of-queue.md)

## Evidence checklist comparison

An offline evaluator scores a fixed template and one captured AI response on five synthetic cases. The report counts missing requirements, omitted available evidence and unsupported claims separately. The comparison is limited to these fixtures. [Evaluation protocol and captured response](docs/checklist-evaluation.md).

## Scope and releases

The lab runs offline with no NuGet feeds. It replays normalized synthetic events using case-supplied trusted receipt references, UTC timestamps and case-specific integer minor units. Portfolio replay ranks tasks without summing different currencies. Provider ingestion, identity verification, rule discovery and settlement reconciliation are outside its scope. Event labels are grounded in the [Adyen dispute webhook documentation](https://docs.adyen.com/risk-management/disputes-api/dispute-notifications/).

[v1.3.0](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/tag/v1.3.0) adds multi-case queue replay. [v1.2.0](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/tag/v1.2.0) adds the checklist evaluator. Earlier releases are [v1.1.0](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/tag/v1.1.0) for historical replay and the evidence-linked queue, and [v1.0.0](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/tag/v1.0.0) for the reference scenario. The v1.2.0 release links its tested commit and publishes [SHA-256 checksums](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.2.0/SHA256SUMS.txt).

## Feedback and contributions

Use [GitHub Issues](https://github.com/pouriajamali/payment-dispute-deadline-lab/issues) for questions, bugs or proposed changes. For a bug, include the release or commit, SDK version, reproduction command, and expected and actual results with a synthetic fixture. For changes to replay behavior, run the Quickstart checks locally and include the fixture and expected result that exercise the change.

Use the [private reporting instructions](SECURITY.md) for security issues.

Author and maintainer: [Pouria Jamali](https://github.com/pouriajamali). [MIT License](LICENSE).
