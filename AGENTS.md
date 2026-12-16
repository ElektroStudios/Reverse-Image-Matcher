# Repository Instructions

## Mandatory Project Skill

Always use the `reverse-image-matcher` skill when developing, reviewing,
fixing, refactoring, testing, documenting, versioning or
releasing the code in this repository. This skill contains the project-specific architecture, safety invariants and regression requirements.

### Agent-specific skill resolution

Load the skill from the directory appropriate to the
current agent environment:

- OpenAI Codex:
  `.agents/skills/reverse-image-matcher/SKILL.md`

- Anthropic Claude:
  `.claude/skills/reverse-image-matcher/SKILL.md`

- Other agents:
  Prefer their native skill discovery mechanism.
  Otherwise, use the `.agents/skills/` version.

Load only one version of the skill.
Do not merge or simultaneously load provider-specific
versions of the same skill.

If the preferred version is unavailable, fall back to
the `.agents/skills/` version, if available.

Resolve all reference documents and scripts relative
to the selected skill directory.

Read all relevant reference documents required by the
selected skill and follow its Definition of Done checklist.

If a more specialized skill in the same directory applies
to the task, use it for that part of the work.

If no version of the skill is accessible, explicitly
report this limitation. Do not invent its instructions
or claim compliance with an unread skill.

## General Requirements

- Preserve existing functionality and avoid regressions.
- Repository-specific conventions take precedence over
  general-purpose coding skills.
- Explicit user instructions take precedence over
  skill defaults.
- Never commit or push changes unless explicitly authorized.
- Preserve existing uncommitted changes.
- Always report actual verification results and distinguish
  static analysis, compilation and executed tests.
- Never claim that unexecuted tests have passed.

## Reverse Image Matcher — non-negotiable rules

- Work from the user's latest source/archive, preserving their analyzer fixes and unrelated edits. Do not edit when asked only for suggestions or confirmation.
- VB.NET: `Option Strict On`, `Option Explicit On`, `Option Infer Off` in every handwritten file and in project defaults. Explicit types for locals, loops, resources, parameters and function returns. No anonymous-type workarounds, implicit Object declarations or blanket analyzer suppressions.
- Preserve the local two-folder workflow, `Unidentified image` terminology, .NET 10 x64 target and assembly/file versions unless explicitly requested otherwise.
- Never rename the original reference image. Keep the numbered-filename protection, collision checks, exact journal identity and undo of both renames and filename-preserving confirmations.
- Keep transient busy guards separate from Enabled/focus/appearance. Do not reintroduce Scan images color flicker, Space-key focus loss or a session that never finishes. Keep the log splitter live and avoid repeated preview decoding while dragging.
- Read `references/project-behavior.md` relative to the selected skill directory. Treat it as the regression checklist for affected behavior.
- Preserve every README badge and its Screenshots section. Keep both skill copies synchronized and never modify `CLAUDE.md` without permission.
- Windows build, tests and GUI execution are distinct verification steps. Report blocked checks honestly; a static review is not a successful build.
