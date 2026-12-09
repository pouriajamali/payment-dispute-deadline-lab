# Dispute Deadline Replay

A synthetic C# / .NET 10 lab for a single payment dispute. A defense receipt at **11:59 UTC** meets the case cutoff of **12:00 UTC**. A confirmation received at **12:03 UTC** is late. An arrival-only comparison incorrectly calls the submission late. A provisional reversal is followed by a duplicate delivery and a second chargeback.

**Author and maintainer:** [Pouria Jamali](https://github.com/pouriajamali) · MIT

![Reference case with occurrence and receipt rows](docs/preview.png)

## Quickstart

From the extracted source ZIP or repository root with the .NET 10 SDK (`global.json` selects 10.0.303 or a later patch in that feature band):

```shell
dotnet run --project tests/Checks.csproj -- fixtures
dotnet run --project src/DisputeLab.csproj -- replay fixtures/reference.json --as-of 2026-10-15T12:21:00Z --walkthrough --html dispute-demo.html
```

Open `dispute-demo.html` in a browser and select an event to inspect its record. Choose an as-of time to see the queue and balance before and after the retry. Omit the walkthrough flag to emit a single state. The case contract supplies the cutoff, even when replaying an earlier snapshot. The CLI emits the same JSON used by the HTML. The output should show `SUBMITTED_ON_TIME`, `RECEIVED_LATE`, `RECONCILE_SECOND_CHARGEBACK`, and `SECOND_CHARGEBACK` with a net movement of **−12900 EUR minor units**.

[Reference fixture](fixtures/reference.json) · [Independent expected output](fixtures/reference.expected.json) · [Executable checks](tests/Program.cs) · [Replay ADR](docs/0001-replay-contract.md)

[Snapshot expectations](fixtures/replay.expected.json) · [Historical replay and queue ADR](docs/0002-as-of-queue.md)

## Evidence checklist comparison

The offline evaluator compares a fixed template and a captured AI response on five synthetic cases. It reports missing requirements, omitted available evidence, and claims without witnesses separately. [Reproduce the comparison and inspect the captured response](docs/checklist-evaluation.md).

## Scope

The lab uses normalized synthetic events, a trusted case contract, a receipt reference supplied by that contract, UTC timestamps, and signed net movement in one currency. The event labels are grounded in the [Adyen dispute webhook documentation](https://docs.adyen.com/risk-management/disputes-api/dispute-notifications/). The local ID, receipt record, event times and case cutoff are synthetic. The sample runs offline with no NuGet feeds. It models the reference path and exposes observed effects for that case. Provider payload ingestion, identity verification, contractual rule discovery, and settlement reconciliation are outside the lab.
