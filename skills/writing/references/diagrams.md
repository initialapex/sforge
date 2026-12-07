# Diagrams

Diagrams drift faster than any other text: nobody updates a box when a reference changes. So a diagram is
either thrown away after use or generated from the code; it is never kept up to date by hand.

| Diagram | Purpose | Lifetime |
|---------|---------|----------|
| Design sketch (a proposed structure, a flow being discussed) | Agree on a design | Drawn by hand, shown in the conversation or the PR discussion, then dropped |
| Current structure (projects, modules, dependencies) | Help a reader find their way | Generated from the code, limited to one level the reader needs |
| Behavior flow (a sequence for one scenario) | Explain or debug one path | Generated on demand by reading the code or a run's log; not kept |
| Architecture rules (what may depend on what) | Keep the structure | Written as architecture tests, not as a diagram |

## Format

Mermaid in Markdown: GitHub and GitLab render it, it diffs as text, and a script can write it.

```mermaid
graph LR
  Ui[Billing.Ui] --> Domain[Billing.Domain]
  Ui --> Storage[Billing.Storage]
  Storage --> Domain
```

- Take every node and edge from the source: the `ProjectReference` entries of the `.csproj` files, the
  `#include` lines, the `REQUIRES` of ESP-IDF components, the namespaces used. Never draw an edge from memory
  or from how the design is supposed to be.
- One level per diagram, a dozen nodes at most. Leave out test projects unless the reader asks about tests,
  and say so in a line under the diagram.
- State the arrow's meaning once ("A --> B: A references B").

## When asked to add a diagram to the documents

A diagram committed to a document is a copy of the code's structure. Commit one only when it stays current
without anyone remembering to update it:

1. Write a small script next to the documents (PowerShell on Windows projects) that reads the source and
   writes the Mermaid block between markers in the document
   (`<!-- begin generated: tools/Update-ArchitectureDiagram.ps1 -->` ... `<!-- end generated -->`).
2. Give it a check mode (`-Check`) that exits non-zero when the document differs from what it would write,
   and propose running the check in CI or in the release checks.
3. Run it, commit the script and the document together, and say in the commit how to regenerate.

If the developer does not want a script, show the generated diagram in the reply or the PR instead of
committing it, and say that a committed hand-written copy would drift. Ask before committing one anyway.

A sequence diagram for a single scenario, or a design sketch, is not committed: put it in the reply or the
PR discussion.

## Checklist

- Every edge exists in the source; no edge in the source is missing at the chosen level.
- A committed diagram has its generator and a check next to it.
- The diagram fits one screen and answers one question.
