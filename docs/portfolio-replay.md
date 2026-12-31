# Upgrade to portfolio replay in v1.3.0

[Pouria Jamali](https://github.com/pouriajamali) · [MIT](../LICENSE)

The existing `replay CASE.json` command and its JSON contract still work. The new `replay-portfolio PORTFOLIO.json` command accepts an object with a `cases` array. Each entry has the same `contract` and `events` as an existing case file and may include a `closure`. Wrap existing case objects in that array to migrate them. The portfolio result contains `observedAt`, `cases` with their projected state and visible closure, and the ranked `queue`.

## Ordering and isolation

At an as-of instant, the queue uses the case cutoff first. For an equal cutoff, the action order is reconcile second chargeback, review submission evidence, prepare defense, review late submission, monitor reversal, then await confirmation. Case IDs break remaining ties using case-sensitive ordinal ordering. Rank is one-based and can move as entries arrive or leave. The stable work identity is the case ID plus action. Each case supplies at most one item per action.

Case IDs must be unique in the input. An event ID is scoped to its case. A repeat with the same canonical payload is visible as a duplicate and leaves the queue and money unchanged. Conflicting visible payloads under the same event ID in one case reject the portfolio. Currency and signed integer minor units belong to each case. The queue compares cutoffs and actions and has no total across currencies.

The cutoff is inclusive. Event receipt controls when evidence becomes visible. Event occurrence decides submission timeliness. CASE-A's proof occurred at 11:59:59 UTC and becomes visible at 12:00:04 UTC, after its 12:00:03 confirmation. The replay classifies it as submitted on time with late confirmation and removes only CASE-A's evidence-review task.

An optional closure contains UTC `occurredAt`, `receivedAt`, and a nonblank `evidenceRef`. A visible closure suppresses all tasks for that case and preserves the financial projection and evidence. In the fixture, CASE-C remains in the queue at 12:00:05 and drops out at 12:00:06, when the closure arrives. One closure per case is supported. The input contract treats closure as final for queue membership.

## Reproduce

```shell
dotnet run --project tests/Checks.csproj -- fixtures
dotnet run --project src/DisputeLab.csproj -- replay-portfolio fixtures/portfolio.json --as-of 2026-10-15T12:00:05Z --html portfolio-demo.html
dotnet run --project src/DisputeLab.csproj -- replay-portfolio fixtures/portfolio.json --as-of 2026-10-15T12:00:06Z
```

At 12:00:05 the order by case and action is CASE-D evidence review, CASE-C second-chargeback reconciliation, CASE-C evidence review, then CASE-B late-submission review. At 12:00:06 only CASE-D and CASE-B remain. Select a case in the offline HTML to inspect its state, net movement and repeats.

[Fixture](../fixtures/portfolio.json) · [Independent expected snapshots](../fixtures/portfolio.expected.json) · [Portfolio checks](../tests/PortfolioChecks.cs)

The lab operates on a synthetic batch in memory. It uses the fixture's cutoffs and closure evidence, has no provider integration, and models neither a persistent operator queue nor reopening. A malformed case fails the whole batch before output. The sort rule is a lab policy with no claim about scheme or SLA priorities.
