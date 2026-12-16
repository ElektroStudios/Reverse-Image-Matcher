# Reverse Image Matcher — repository discovery

## Source of truth

- Inspect the user's latest working tree or archive before editing. Prior generated ZIPs are not authoritative after the user supplies a newer one. Compare changes against that baseline, including user analyzer fixes. Read `AGENTS.md` and the selected skill; do not simultaneously load the Claude and Codex copies.
- Project identity: `Reverse Image Matcher` (display/title/product), `ElektroStudios/Reverse-Image-Matcher` (repository), `ReverseImageMatcher` (executable and namespace prefix). Do not reintroduce `WallpaperMatcher`, `AI Wallpaper Source Matcher`, `AI Image Source Matcher` or AI-specific UI terminology except for intentional legacy compatibility. Use `Unidentified image` in the UI and documentation. Existing internal `generated` names may be retained when renaming would be unrelated churn; `query` is appropriate for matching algorithms.
- Initial release: v1.0 in `Docs/CHANGELOG.md`; package/product `1.0.0` and assembly/file version `1.0.0.0`. Version defaults are in `Source/Directory.Build.props` and WinForms also declares product/version metadata. Do not bump without approval.
- Apache License 2.0 for the repository; third-party dependencies and model have their own licensing terms. Preserve the existing license, funding, disclaimer and attribution.

## Actual layout

| Path | Purpose |
|---|---|
| `Source/ReverseImageMatcher.slnx` | SDK-style .NET 10 solution. |
| `Source/Directory.Build.props` | Global VB strict typing, deterministic build and version defaults. |
| `Source/ReverseImageMatcher.Core/` | `net10.0`; Files, Imaging, Matching, Models, Storage. |
| `Source/ReverseImageMatcher.WinForms/` | `net10.0-windows`, x64; `Program`, `MainForm`/designer, `PreviewRenderer`, `ReviewNavigation`, `ApplicationDataPaths`, `Theming`. |
| `Source/ReverseImageMatcher.Tests/` | xUnit v2 Core regression suite. |
| `Source/ReverseImageMatcher.WinForms.Tests/` | xUnit v2 Windows/STA regression suite. |
| `Source/Download-ModelAndBuild.ps1` | Verified model download, optional build/tests/launch. |
| `Source/models/dinov2-small.onnx` | External model downloaded on demand; ignored by Git. |
| `Source/ReverseImageMatcher.WinForms/Assets/ReverseImageMatcher.ico` | Multiresolution executable and main-form icon; embedded resource. |
| `README.md`, `Docs/CHANGELOG.md`, `Images/` | Public documentation, release history, screenshots/assets, including `Images/App.png` derived from the application ICO. |
| `.github/workflows/build.yml`, `appveyor.yml`, `.sonarcloud.properties` | Windows CI and SonarQube Cloud configuration. |
| `.agents/skills/reverse-image-matcher/`, `.claude/skills/reverse-image-matcher/` | Identical skill copies; load only the appropriate one. |

## Architecture and dependencies

Inspect the actual `.vbproj` files before changing code or packages. At initial commit, ONNX Runtime DirectML 1.24.4, Microsoft.AI.DirectML 1.15.4, SkiaSharp and NativeAssets.Win32 3.119.1, Microsoft.Data.Sqlite and System.IO.Hashing 10.0.14; xUnit 2.9.3, runner 3.1.1 and Microsoft.NET.Test.Sdk 17.14.1. Do not upgrade or migrate dependencies as a side effect of a fix. SDK-style projects include VB source automatically; check resource declarations and avoid duplicate compile items.

- `DinoFeatureExtractor` produces global/mean embeddings and spatial descriptors; `ImageMatcher` ranks by global and spatial similarity. `ReviewSession` owns indexing, feature extraction and ranking. Do not change model, preprocessing, vector layout, weights or cache keys without a deliberate migration and matching quality tests.
- `FeatureStore` owns SQLite access; `RenameService` owns filename planning, journal validation, safe filesystem moves, recovery and undo. `ImageFiles` owns supported extensions, path validation and enumeration.
- `MainForm` coordinates asynchronous review, transient UI state and session undo; `ReviewNavigation` handles queue positions. `PreviewRenderer` loads bounded previews. `Theming` contains dark controls, splitter, coordinated layout and fixed confirmation dialogs. See [project-behavior.md](project-behavior.md).
- `Program` starts a single STA instance, initializes dark mode/DPI and acquires current plus legacy mutexes. `ApplicationDataPaths` migrates local data. Application data is `%LOCALAPPDATA%\Reverse Image Matcher` (`index.sqlite3`, activity log, backups), not the repository.

## Commands (Windows, repository root)

```powershell
Set-Location Source
.\Download-ModelAndBuild.ps1 -SkipBuild -NoPause
dotnet restore .\ReverseImageMatcher.slnx
dotnet build .\ReverseImageMatcher.slnx -c Release --no-restore
$env:REVERSE_IMAGE_MATCHER_TEST_MODEL = (Resolve-Path .\models\dinov2-small.onnx).Path
dotnet test .\ReverseImageMatcher.slnx -c Release --no-build
```

Remove `-NoPause` for the interactive script if desired. The executable is `Source/ReverseImageMatcher.WinForms/bin/Release/net10.0-windows/ReverseImageMatcher.exe` for the ordinary non-RID build. A publish for `win-x64` may use a different path. Native DirectML and SkiaSharp dependencies must be available in the actual runtime/publish output. Tests and GUI checks require Windows; do not infer Windows compatibility from an isolated Linux compile probe.

## Change scope

Inspect callers, tests and current behavior before changes. Preserve existing file formats, cache schema, migrations, UI naming, project paths, resources, code style and user changes. Treat the personal default folder paths in the current source as existing behavior; do not use them in documentation or tests, and do not silently change them during unrelated tasks. No personal data in fixtures. Do not create releases, external projects, tokens, commits or pushes without authorization.
