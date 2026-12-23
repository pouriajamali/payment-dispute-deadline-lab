# Dispute Deadline Replay

Maintained by [Pouria Jamali](https://github.com/pouriajamali) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

A **C# / .NET 10 lab for payment dispute operations**. Replay a case as an operator saw it at any UTC instant and inspect the evidence behind the next action. In the reference case, a trusted receipt proves the defense was submitted at 11:59 UTC, before the 12:00 cutoff. The confirmation arrives at 12:03. A rule based only on when the confirmation arrived would mark the defense late.

[Download the interactive HTML demo](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.2.0/dispute-demo.html) · [Latest tested release](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/latest) · [Run locally](#quickstart)

[![Case DISPUTE-042 in UTC. Defense submitted at 11:59, before the 12:00 case cutoff. Confirmation received late at 12:03.](docs/deadline-timeline.png)](docs/preview.png)

Open the downloaded HTML in your browser. Select an as-of time to move through the case, or select an event to see when it happened and when it became visible. [View the full demo screenshot](docs/preview.png).

## What the replay shows

| As of UTC | What the operator sees |
| --- | --- |
| 12:03 | The defense was submitted on time. The confirmation arrived late. |
| 12:14 → 12:15 | A provisional reversal brings observed net movement to zero. A retry is visible in the timeline and leaves the queue and balance unchanged. |
| 12:21 | A second chargeback creates a reconciliation task tied to `evt-second`. Observed net movement is **−12,900 EUR minor units**. |

The cutoff comes from the case contract and is inclusive. The defense window stays open through the cutoff while neither a receipt nor a confirmation is visible. Insufficient submission proof requires review once the cutoff passes or a receipt or confirmation becomes visible. The replay reports the defense window, the operations queue, and observed financial movement separately.

## Quickstart

From the [v1.2.0 source ZIP](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.2.0/payment-dispute-deadline-lab-v1.2.0-source.zip) or the repository root, use the .NET 10 SDK. `global.json` selects SDK 10.0.303 or a later patch in that feature band.

```shell
dotnet run --project tests/Checks.csproj -- fixtures
dotnet run --project src/DisputeLab.csproj -- replay fixtures/reference.json --as-of 2026-10-15T12:21:00Z --walkthrough --html dispute-demo.html
```

The checks report **83 passes** in v1.2.0. The CLI prints the JSON used by `dispute-demo.html`. At the requested time, expect `SUBMITTED_ON_TIME`, `RECEIVED_LATE`, `RECONCILE_SECOND_CHARGEBACK` and `SECOND_CHARGEBACK`. Omit `--walkthrough` to emit a single state. The replay command exits with `0` on success and reports input or argument errors on standard error with exit code `2`.

[Reference fixture](fixtures/reference.json) · [Independent expected output](fixtures/reference.expected.json) · [Snapshot expectations](fixtures/replay.expected.json) · [Executable checks](tests/Program.cs)

[Replay contract](docs/0001-replay-contract.md) · [Historical replay and operations queue](docs/0002-as-of-queue.md)

## Evidence checklist comparison

An offline evaluator scores a fixed template and one captured AI response on five synthetic cases. The report counts missing requirements, omitted available evidence and unsupported claims separately. The comparison is limited to these fixtures. [Evaluation protocol and captured response](docs/checklist-evaluation.md).

## Scope and releases

The lab runs offline with no NuGet feeds. It replays a single case with normalized synthetic events, a case-supplied trusted receipt reference, UTC timestamps and integer minor units in one currency. Provider ingestion, identity verification, rule discovery and settlement reconciliation are outside its scope. Event labels are grounded in the [Adyen dispute webhook documentation](https://docs.adyen.com/risk-management/disputes-api/dispute-notifications/).

[v1.2.0](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/tag/v1.2.0) adds the checklist evaluator. Earlier releases are [v1.1.0](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/tag/v1.1.0) for historical replay and the evidence-linked queue, and [v1.0.0](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/tag/v1.0.0) for the reference scenario. The v1.2.0 release links its tested commit and publishes [SHA-256 checksums](https://github.com/pouriajamali/payment-dispute-deadline-lab/releases/download/v1.2.0/SHA256SUMS.txt).

## Feedback and contributions

Use [GitHub Issues](https://github.com/pouriajamali/payment-dispute-deadline-lab/issues) for questions, bugs or proposed changes. For a bug, include the release or commit, SDK version, reproduction command, and expected and actual results with a synthetic fixture. For changes to replay behavior, run the Quickstart checks locally and include the fixture and expected result that exercise the change.

Use the [private reporting instructions](SECURITY.md) for security issues.

Author and maintainer: [Pouria Jamali](https://github.com/pouriajamali). [MIT License](LICENSE).
