# Testing and verification

## 1. Test the actual contract

- Use the existing test project, runner, fixtures and conventions. The existing projects use xUnit v2 and VSTest; keep their framework and fixtures unless a migration is expressly requested. If tests or source are missing, report the limitation; do not invent missing production behavior.
- Mirror production namespaces and directory organization. Respect VB `RootNamespace` and test assembly visibility. Do not duplicate existing fixtures, helpers or test classes. Add explicit project inclusions for legacy projects where necessary.
- Write independent tests against expected behavior, not merely the implementation. Include normal cases, exact boundaries, invalid arguments and exception types/parameter names, null/empty values where meaningful, state transitions, culture, ordering, resource cleanup, cancellation, concurrency and relevant platform differences. Prioritize regression tests for every fixed defect; reproduce the failure before the fix when practical.
- Test public contracts first. Use existing supported access mechanisms for nonpublic functionality only when necessary. Use parameterized tests for genuine input variations. Avoid trivial coverage inflation, nondeterministic sleeps, test-order dependence and overly broad mocks. With the actual xUnit version, verify assertion overloads; use explicitly typed `IEnumerable(Of T)` comparisons when necessary to avoid ambiguous array overloads.
- Isolate tests with temporary files, deterministic seeds, independent state and explicit cleanup. Never use the user's personal files, production credentials or network services as ordinary test fixtures. Restore modified global state and prevent parallel interference. For GUI and native tests, respect STA, message pumping, architecture and platform requirements. Compare native behavior with standard controls when the contract requires parity.
- Do not delete, skip or relax a failing assertion just to pass. Diagnose the implementation or demonstrate why the expectation is wrong. Use the runner's supported skip mechanism for genuinely unavailable prerequisites, with a reason; never silently return from an unexecuted test and count it as passed. Distinguish tests from opt-in diagnostics and integration tests.

## 2. Establish the verification environment

- Respect static-only and review-only requests. If execution is forbidden, do not build, restore, run or install. Static verification still includes inspecting signatures, paths, references, project files, tests, and the diff.
- Detect actual tools (`dotnet --info`, available MSBuild, language interpreter, compiler and test runner as relevant). On Windows, use installed Visual Studio tooling or `vswhere` when needed. On Linux/macOS, check SDK and platform support; never assume a fixed installation path, installed package, network access or Windows GUI support.
- Determine target SDKs, reference assemblies, dependencies and build commands from the project and CI. Legacy .NET Framework desktop projects may require Windows MSBuild or reference assemblies; modern SDK builds do not prove compatibility with net48. Use existing packages and restore policy. Do not install SDKs, update packages, modify the system or run a release build pipeline without authorization where that would exceed scope.
- Build the real affected projects/configurations when permitted; do not treat stub compilation, separate snippets or another framework as full project verification. A compile probe may verify a narrowly scoped claim; document precisely what it proves. Check official documentation for target API or ABI claims that cannot be tested directly.

## 3. Run and record

Typical commands for SDK-style .NET projects, **after** resolving actual paths and confirming compatibility:

```text
dotnet build "<actual-solution-or-project>" -c Release
dotnet test "<actual-test-project>" -c Release --no-build
```

Use `--no-build` only after a successful build of that exact test project and configuration. This repository uses xUnit v2 and the VSTest adapter; do not substitute a standalone xUnit v3/Microsoft Testing Platform executable.

- Capture the real exit status immediately (PowerShell `$LASTEXITCODE`, POSIX `$?`, CMD `%ERRORLEVEL%` in a suitable context) and retain enough output to diagnose failures. Do not pipe into filters that hide errors or successful-looking partial output. Never use stale binaries after a failed build.
- Run focused tests first, then the relevant suite and broader regression coverage when feasible. Verify every affected target and platform where supported. Compare warnings and errors with the actual baseline; aim for no new diagnostics and zero warnings where achievable within scope.
- Inspect the final diff, resource inclusion, encoding, API compatibility, and relevant tests even when builds run. Check documentation links, CI paths, YAML syntax, and package inventory if changed.
- Report separately: static checks; compiled projects and targets; executed test counts (passed, failed, skipped); tests added but not executed; GUI, installer, native or platform checks not run. Provide concrete manual verification steps for blocked runtime checks. Never claim that an unexecuted test passed or that a successful build proves GUI behavior.


## Reverse Image Matcher regression matrix

Build the real solution and run both `Source/ReverseImageMatcher.Tests` and `Source/ReverseImageMatcher.WinForms.Tests`. See [project-discovery.md](project-discovery.md) for commands. On Windows, use an x64 .NET 10 SDK and the actual desktop runtime; keep the test helpers' STA execution. For genuine inference, set `REVERSE_IMAGE_MATCHER_TEST_MODEL` to the verified ONNX file. The existing `OptionalRealModelSmokeTest` returns early without this variable; a passing count alone is not evidence that inference ran. Report whether the model was actually configured. Do not weaken existing tests or introduce more silent early-return test cases.

| Area | Required cases when affected |
|---|---|
| Index/review lifecycle | Empty/all accepted queue, last accepted/skipped/already-named image, no-model initialization when nothing pending, cancellation/failure; Browse/Stop and final progress; undo survives completion. |
| Navigation and focus | Reject repeatedly via Space; rapid clicks ignored while busy; Scan remains blue during navigation; skip/previous reset candidate rank; accepted paths skipped; candidate bounds 1/999; unreadable preview. |
| Filename planning | Case-insensitive stems, positive ASCII suffix, original stem already numbered, extension preservation, mixed extensions, occupied targets, overflow, repeated acceptance idempotence; separate roots and reparse points. |
| Omission and undo | Checkbox both states; best-ranked candidate only; alternate manually selected same-name match; no undo for auto-skip; exact-record undo for rename and confirmation; withdrawn confirmation remains reviewable with auto-skip on. |
| Storage and hash | File change invalidates identity/cache; pending legacy rename recovery; old/new digest verification at sizes 0, 1, 65535, 65536, 65537, 70002, 131072; changed bytes rejected; backup/reset and folder migration conflicts. |
| Native and visual | Real-model CPU smoke test, DirectML fallback and native DLL presence in publish; preview double-click uses actual path; tooltip hidden only when populated; caption measurements, equal widths, DPI, log splitter limits, fixed dialog icons. |
| Progress and layout | Per-file progress, coalesced latest value and final flush; continuous splitter motion without ghosts/flicker; no repeated image decoding during drag, exact final height and hide/show restore. |

Manual Windows checks for UI changes: repeat keyboard review actions without focus jumping, drag the log splitter rapidly with populated previews and log text, resize the form with setup/log hidden/shown, verify button captions/colors and open both full-size images. Confirm the final comparison unlocks folder controls. A headless STA test or successful compilation does not establish visually glitch-free painting. When a Windows SDK or GUI is unavailable, state it explicitly and provide targeted steps for the owner instead of claiming verification.
