# Documentation, CI and release workflow

## 1. README and documentation

- Preserve the repository's existing Markdown/HTML style, badges, sections, images, attribution, funding links, legal notices and relative paths. Maintain the repository README structure: Introduction, Motivation, Screenshots, Videos, Features, Limitations, Requirements, Getting Started, Change Log, Credits, Contributing, Beyond Contribution and Disclaimer. Always preserve every badge and the Screenshots section, including the reserved screenshot path until actual images are supplied. Do not remove badges, change their design or replace owner/funding links.
- Replace template placeholders with verified project facts when initializing. Do not invent screenshots, download links, releases, compatibility, benchmarks, dependencies or features. Remove or mark unused example sections rather than presenting them as finished documentation. Use actual repository names in links and badges.
- Update affected user-visible descriptions, examples, options, limitations, requirements and configuration when code behavior changes. Verify changed relative links with their exact case; do not silently change existing legal/ownership/funding information.
- Keep code and repository documentation in English by default. Write accurate, useful descriptions of the user-visible result, not a transcript of implementation work.

## 2. Changelog and versions

`Docs/CHANGELOG.md` uses this layout for future releases (example only; do not invent versions):

```markdown
# Actual Project Name Change Log 📋

## v1.1 *(current)* 🆕
#### 🚀 New Features:
    • Description
#### 🛠️ Fixes:
    • Description
#### 🌟 Improvements:
    • Description

## v1.0 🔄
Initial Release.
```

- Preserve the actual project's existing heading levels, emoji, bullet style, ordering, version scheme and historical entries. Use only relevant sections. The example versions are not real releases; initialize them only from known project history.
- Update the changelog when requested or when a relevant user-visible change belongs in an existing development/release entry. Do not invent a release or bump a version merely because code changed. If a new entry is explicitly requested, synchronize actual version metadata in the same delivery. If instructed to use the same release/commit, update the existing entry and do not bump.
- Discover actual version sources: `AssemblyInfo.vb`/`.cs`, SDK project properties, `Directory.Build.props`, application constants, manifests, installers, package metadata, README and any existing release scripts. Preserve version semantics (e.g. assembly identity may intentionally differ from product version). Avoid blind global replacement. Only change metadata that actually belongs to the release.
- When adding a new current version, remove the old current marker according to the project's history format; never rewrite historic content without reason. Verify version consistency and package names. A release must not be published, tagged or uploaded without explicit authorization.

## 3. CI and SonarQube Cloud

- Inspect the actual `.github/workflows/build.yml`, `appveyor.yml`, `.sonarcloud.properties`, project paths and project type before editing. The actual Windows CI targets `Source/ReverseImageMatcher.slnx` with .NET 10. Keep appropriate pinned action versions and do not update dependencies or toolchains merely as part of an unrelated code edit.
- Validate actual solution name, extension, build configuration, runner, build command and artifact paths. Ensure tests run where appropriate and that failure exit codes are propagated. Do not deploy, register external services, create secrets or change access settings implicitly.
- Keep credentials in the CI secret store or environment; never copy values into source, commands shown in logs, ZIPs or documentation. Refer to secret names only. Check behavior on pull requests where secrets may be unavailable.
- The project excludes test folders with `sonar.exclusions=Source/**/*Tests*/**` as part of the full exclusion list. This matches files under folder names containing `Tests` at any depth under `Source` with that case. If the task is to exclude test folders, inspect actual casing, analysis base directory and source/test classification. Source exclusions and test exclusions are distinct. Do not exclude legitimate tests solely to hide diagnostic or coverage problems. Check the actual scanner and effective configuration: explicit CI scanner parameters can override settings elsewhere, and not every scanner consumes `.sonarcloud.properties`. Keep intended exclusions consistent without accidentally discarding existing file-type exclusions.
- CI syntax validation is not proof of a successful remote workflow. Report which commands/configurations were inspected or executed and what remains unverified.

## 4. Packaging and release preparation

- Use real build outputs and documented artifact locations. Verify dependencies, runtime prerequisites, architecture, resources, installer metadata, licenses and intended package contents. Do not claim a working installer or binary if it was not produced and checked.
- Keep source delivery distinct from distributable binaries. Do not bundle build caches, private data, machine-specific paths or unrelated files. Follow [delivery-and-git.md](delivery-and-git.md).


## Reverse Image Matcher release and CI specifics

- Use `Reverse Image Matcher`, `ElektroStudios/Reverse-Image-Matcher`, `ReverseImageMatcher.exe` and Sonar key `ElektroStudios_Reverse-Image-Matcher` (verify the external project key if configured differently). AppVeyor uses Visual Studio 2026; GitHub Actions uses Windows and .NET 10. Keep action SHA pins and actual solution paths. No legacy .NET Framework/MSBuild templates in active workflows.
- Preserve exclusions for both test projects and both agent skill directories, model weights, output folders and the original template's non-source file patterns. SonarScanner for .NET needs effective begin arguments; keep `.sonarcloud.properties` and workflow exclusions aligned. `sonar.dotnet.excludeTestProjects=true` does not mean tests are skipped by the build/test pipeline. When `SONAR_TOKEN` is unavailable, build/test still run; never print or invent a token. CI verification is not complete until the actual hosted runs are observed.
- Download using `Source/Download-ModelAndBuild.ps1 -SkipBuild -NoPause` in unattended CI; validate SHA-256 before using the model. The script must retain its documented interactive behavior unless explicitly overridden. CI artifacts contain the WinForms `win-x64` framework-dependent publish output, license and downloader, not test binaries or model weights. Users can run the packaged downloader with `-SkipBuild` next to the executable. Verify native DirectML and model-path handling when changing packaging.
- Keep `Source/models/` and root `models/` out of Git, along with generated artifacts, SQLite data and IDE user files. Do not commit the 89 MB ONNX model, build binaries or local data. Do not claim a release/download already exists when only preparing an initial commit. Keep assembly/file version `1.0.0.0` until the owner requests a release change. Keep screenshots truthful; retain the placeholder without inventing image files. Preserve `CLAUDE.md` and synchronize both skill copies when changing the instructions.
