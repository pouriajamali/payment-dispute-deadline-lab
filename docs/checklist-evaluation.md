# Synthetic evidence checklist evaluation

Five hand-authored cases span four fictional reason policies. The cases include a courier label without delivery, an invoice without customer authorization, and a case with no documents. The rules and adjudicated evidence pairs were fixed before receiving the candidate. These fixtures exercise the scoring protocol independently of the dispute replay.

## Reproduce

```shell
dotnet run --project src/DisputeLab.csproj -- checklist fixtures/checklist/input.json fixtures/checklist/gold.json fixtures/checklist/candidate.json
```

[Input and rules](../fixtures/checklist/input.json) · [Frozen gold](../fixtures/checklist/gold.json) · [Prompt](../fixtures/checklist/prompt.txt) · [Captured candidate](../fixtures/checklist/candidate.json) · [Expected totals](../fixtures/checklist/expected.json)

The fixed template requests order record, customer communication and delivery confirmation in every case. It claims support for documents indexed under those types. The AI candidate is one structured response captured from a Codex model during this project. It saw only the public synthetic input and prompt. The JSON preserves its substantive response. Scoring runs locally and offline with the .NET CLI. No compatible on-device model or inference runtime was found, and the precise hosted model identifier was unavailable in the capture.

| Method | Missing requirements | Omitted available evidence | Unsupported claims | Extra requirements |
| --- | ---: | ---: | ---: | ---: |
| Fixed template | 5 | 3 | 1 | 7 |
| Captured candidate | 0 | 0 | 0 | 0 |

A missing requirement is an expected checklist key absent from the response. Omitted evidence is a supported requirement/document pair absent from the claims. An unsupported claim is a pair absent from the hand-adjudicated gold. An extra requirement is a requested key outside that case's declared rules. Each count is per unique key or pair within a case. The report returns the individual keys and pairs behind each total. Missing source evidence counts as an omitted witness only if the gold lists a supporting document in the input.

The benchmark measures agreement with a small synthetic reference. Checklist generation and scoring have no path to case deadlines, operator tasks, or financial state. To evaluate another model, run the recorded prompt with `input.json` and score its JSON response against the unchanged gold.
