# Tagging tests with acceptance case ids

An acceptance case id has the form `<feature>.<case>`, lowercase words joined by hyphens:
`device-list.reconnect-refresh`. The same id tags the tests, names the case in the spec, the feature map, and
the PR. Never invent an id: take it from the spec; if the spec has no ids, ask before tagging.

## Per framework

| Framework | Tag | Run one case |
|-----------|-----|--------------|
| xUnit | `[Trait("AC", "device-list.reconnect-refresh")]` | `dotnet test <project> --filter "AC=device-list.reconnect-refresh"` |
| MSTest | `[TestCategory("device-list.reconnect-refresh")]` | `dotnet test <project> --filter "TestCategory=device-list.reconnect-refresh"` |
| NUnit | `[Property("AC", "device-list.reconnect-refresh")]` | `dotnet test <project> --filter "AC=device-list.reconnect-refresh"` |
| MSTest, VS2012 | `[TestCategory("device-list.reconnect-refresh")]` | `vstest.console.exe <dll> /TestCaseFilter:"TestCategory=device-list.reconnect-refresh"` |
| C | the id in the function name, `.` and `-` as `_`: `test_device_list_reconnect_refresh` or `test_device_list_reconnect_refresh_keeps_selection` | the project's own command; see below |

```csharp
// xUnit
[Fact]
[Trait("AC", "device-list.reconnect-refresh")]
public void Reconnect_ShowsTheDeviceOnlineAndKeepsTheSelection() { ... }

// MSTest
[TestMethod]
[TestCategory("device-list.reconnect-refresh")]
public void Reconnect_ShowsTheDeviceOnlineAndKeepsTheSelection() { ... }
```

- Put the tag on each test method, not on the class: sforge reads method attributes.
- A test may carry several ids when it proves several cases; a case may have several tests.
- Other traits stay: `[Trait("Category", "UI")]` next to `[Trait("AC", ...)]` is fine.
- In C, keep the id contiguous in the name so a search for `device_list_reconnect_refresh` finds every test of
  the case. A C test must also be registered in the project's runner (its `main`, its test list, or
  whatever the framework uses), or it never runs.

## How sforge runs one case

`sforge target` (and the verify phase) runs the tests of one case at a time:

- C# without `testCommand`: `dotnet test` on the nearest `.csproj` above the test file, with the filter above.
- `testCommand` in `.sforge.json`: the template runs through `cmd.exe`, with `{case}` replaced by the id and
  `{case_c}` by the C form. Examples: `make -C tests test FILTER={case_c}`,
  `build\host\tests.exe --only {case_c}`. Without a filter in the command, the whole suite runs and the
  log must still show the case's tests.
- C needs `testCommand`; `sforge target` reports "set testCommand in .sforge.json" otherwise. Setting it is
  a change to the repository's configuration: propose the command to the developer.

The log of each run goes to `.sforge/evidence/target/`. Read it: the failure must be the expected one.

## Checklist

- Every case of the spec that is `auto` has at least one test carrying its id.
- Ids are copied exactly (a typo means the case has no test).
- Each tagged test runs alone with the filter and fails or passes on its own, not because of another test.
