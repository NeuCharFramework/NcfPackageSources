---
name: senparc-version-updater
description: Update version metadata for Senparc-prefixed .NET projects. Use when Codex needs to update package versions in .csproj files (preferring .net10+ variants), propagate changed shared .props imports to all importing projects, summarize project changes since the merge-base against master/main, synchronize changed RESX localization keys across languages, add standardized English changelog headers to changed .cs files, append PackageReleaseNotes entries, and recursively bump versions for referencing projects.
---

# Senparc Version Updater

## Inputs

Provide:

1. Repository root path.
2. Target project path (a `.csproj` file or the project directory).
3. Author name for change records (default `Senparc`).

## Run Scanner First

Run:

```bash
python3 scripts/senparc_version_scan.py --root <repo-root> --project <project-path>
```

Use the output JSON as the source of truth for:

1. The selected primary `.csproj` to edit.
2. Changed files in the current update scope: the union of every path touched by every commit in `comparison_base..HEAD`, plus uncommitted changes, across the entire repository. Do not use only the final net diff because it omits files changed and later restored.
3. Changed `.cs` files that must receive header updates (repository-wide). Auto-generated migration files are excluded from this list and reported separately in `skipped_migration_cs_files`.
4. Changed `.props` files and all projects that import them directly or through another `.props` file (`changed_props_importers`).
5. Projects containing any changed file in the commit-path union, `.csproj` files changed directly, and projects affected by changed `.props` imports (`changed_csprojs`) that must receive direct project updates.
6. Direct update roots (`dependency_roots`) and recursive dependent `.csproj` files that need passive version bumps.
7. Comparison baseline metadata (`master/main` branch ref and merge-base commit).
8. Test projects excluded from version updates (`skipped_test_csprojs`). File and `.props` mappings may still include them for impact reporting.
9. Changed `.resx` files, grouped by resource family, for localization key synchronization. Resource files are included in the repository-wide change scope even when their project is not the selected primary project.

All changelog headers, `PackageReleaseNotes` summaries and details, dependency notes, and other text inserted by this skill must be written in English.

Test projects are not released. Never add, update, or remove their `<Version>`, whether directly changed or reached through a dependency, and do not require new package release notes for them. If existing release notes are out of order, reorder their complete entries without changing their content. This includes `*.Tests.csproj`, `*Tests.csproj`, and projects under `Tests`, `*.Tests`, or `*Tests` directories. Continue traversing their references when discovering non-test dependents.

Special skip rules for header updates:

1. Never add header comments to `*.Generated.cs`.
2. If a `*.Generated.cs` change only updates timestamp-like text after regeneration and has no real content change, do not treat it as a changed file.
3. Never add header comments to files under unit test projects (directory names such as `Tests`, `*.Tests`, or `*Tests`).
4. Never add header comments to files under `MultipleDatabase/` directory.
5. Never add header comments to auto-generated EF migration files under a module's `Domain/Migrations/<DatabaseName>/` directory, including migration classes, `*.Designer.cs`, and `*ModelSnapshot.cs`. The next regeneration can overwrite them. Do not add a header, and do not remove an existing one. These files stay in the change set: keep them in `changed_files`, `changed_csproj_to_files`, and `skipped_migration_cs_files`, map their project into `changed_csprojs`, and record the functional migration change in that non-test project's `<Version>` and `<PackageReleaseNotes>`.
6. A deleted `.cs` file or a non-ignorable `*.Generated.cs` file receives no header, but it must still map its containing project into `changed_csprojs`.

## Commit Baseline Rule (Strict)

Before any version decision, resolve comparison baseline in this priority:

1. `origin/master`
2. `origin/main`
3. `master`
4. `main`

Then:

1. Compute `merge-base(HEAD, baseline-branch)` as `comparison_base`.
2. Treat all commits in `comparison_base..HEAD` as this update's commit set, and calculate changed files from the union of paths touched by each commit rather than only `git diff comparison_base..HEAD`.
3. Files changed and later restored within the window still count as touched files and must map to their projects for functional release-note coverage.
4. Include current staged, unstaged, and untracked workspace changes in that union.
5. If no `master/main` branch can be resolved or merge-base fails, stop and report error (do not fallback to other windows).

## Apply Workflow

### 1) Select The `.csproj` To Edit

Follow this selection rule per project directory:

1. If multiple `.csproj` files exist, select `.net10.csproj` or the highest `.netXX.csproj` above 10.
2. If no filename-level `.net10+` candidate exists, select the file with the highest `TargetFramework` major version.
3. If only one `.csproj` exists, use it directly.

Use the scanner's `primary_csproj` and `dependent_csprojs` to avoid inconsistent manual selection.

### 2) Derive New Version From Real Changes

Treat the time window as:

1. Start: scanner output `comparison_base.commit` (merge-base vs `master/main`).
2. End: current workspace state (`HEAD` plus uncommitted files).

Summarize all project updates in this window and decide bump type:

1. `major`: breaking API/behavior or incompatible contract change.
2. `minor`: new non-breaking features/public capability expansion.
3. `patch`: bug fix/refactor/test/docs/passive dependency bump.

If current version contains prerelease suffix (`-preview.N`), preserve prerelease channel and increment its number while applying the major/minor/patch base bump.
For commits that are still unmerged into `master/main` (same `comparison_base..HEAD` window), bump version at most once. Subsequent updates in the same unmerged window must reuse the same version and only append/merge release notes.
Version must be monotonic non-decreasing per project: never lower `<Version>` than the pre-update value. In the same unmerged window, reusing the same version is allowed when only merging release notes.

See [versioning-policy.md](references/versioning-policy.md).

### 3) Update Header Logs In All Changed `.cs` Files

For every file in `changed_cs_files`:

1. Ensure a top-of-file changelog block exists.
2. Use the exact format in [header-template.md](references/header-template.md).
3. Replace `File name` with the actual filename.
4. Set `File description` once and keep it stable afterward.
5. Set the `Created by` date to the file creation date (`creation_date_yyyymmdd` from the scanner, falling back to today).
6. Append one new pair for current change:
   - `Modified by: <author> - YYYYMMDD`
   - `Change description: v<new-version> <summary>`
7. Keep exactly one blank line between modification groups (no extra blank lines).
8. Skip files matched by the special skip rules above (`*.Generated.cs`, unit test project files, `MultipleDatabase/` directory files, and auto-generated files under `Domain/Migrations/<DatabaseName>/`).

If the file already has the block, keep historical entries and append only one new modification group.
Always skip `*.Generated.cs` for header insertion.
Always skip auto-generated migration files under `Domain/Migrations/<DatabaseName>/` for header insertion. Their functional changes must still be recorded in the containing project's `<PackageReleaseNotes>`.
`changed_cs_files` is generated from the repository-wide comparison window, so this step must not filter to the primary project directory.

### 4) Resolve Changed `.props` Imports And Update All Changed Projects

For every changed `.props` file:

1. Resolve explicit `<Import Project="...props" />` paths, including `$(MSBuildThisFileDirectory)` and `$(MSBuildProjectDirectory)`.
2. Follow `.props` -> `.props` imports transitively until all importing `.csproj` files are found.
3. Treat every non-test importing project as directly changed, even if none of its own `.cs` files changed.
4. Add these projects to `changed_csprojs`, `dependency_roots`, and `changed_csproj_to_props_files`.
5. A changed `.props` file does not receive a C# header block; its functional effect must be recorded in every non-test importing project's `<PackageReleaseNotes>`.

For all projects in `changed_csprojs` (any changed project-contained file, directly changed `.csproj`, or changed `.props` imports):

1. Ensure project version metadata and release notes are updated for this window.
2. For the same unmerged window (`comparison_base..HEAD`), version can only bump once per project.
3. If new commits are added before merge, merge details into the same version's release-note block instead of creating a new version entry.
4. If any `.cs` file is edited in this run (including header-only edits), its mapped project in `changed_csprojs` must receive a release-note merge/update in the current version block (no silent skip).
5. If a shared `.props` file changes package/version properties, describe the resulting dependency or compatibility change functionally in each importing project; do not use generic process text.

### 5) Append `<PackageReleaseNotes>` In Selected `.csproj`

In every `.csproj` in `changed_csprojs` (the selected primary must also satisfy Step 4 when affected):

1. Add new entries to existing `<PackageReleaseNotes>` in chronological order, normally at the end.
2. Keep the same leading spaces as the previous line.
3. Do not insert blank lines inside `<PackageReleaseNotes>` (including between entries and detail lines).
4. Use this structure:
   - `[YYYY-MM-DD] vX.Y.Z <one-line summary>`
   - `1. <detail>`
   - `2. <detail>`
5. Include all key updates found in Step 2.
6. Within the same unmerged `comparison_base..HEAD` window, do not create another version bump entry; merge new details into the same `vX.Y.Z` release-note block.
7. `summary/detail` must describe project functional changes (feature, behavior, compatibility, bug fix, UI/UX, dependency adaptation).
8. Do not write process-tracking text in release notes, including but not limited to: `Repository baseline sync`, `sync window`, `comparison_base..HEAD`, or similar window/baseline markers.
9. Write every new summary and detail in English, including passive dependency notes.
10. `<PackageReleaseNotes>` must be located after `<Version>` in the `.csproj` file.
11. `<PackageReleaseNotes>` does not need to be immediately adjacent to `<Version>`. If it is already after `<Version>`, keep its current position (manual placement may exist).
12. If `<PackageReleaseNotes>` appears before `<Version>`, move `<PackageReleaseNotes>` to any valid location after `<Version>` while preserving indentation/content.
13. `<Version>` must be located after `<TargetFramework>` or `<TargetFrameworks>` in the `.csproj` file.
14. `<Version>` does not need to be immediately adjacent to `<TargetFramework>`/`<TargetFrameworks>`. If it is already after framework tags, keep its current position.
15. If `<Version>` appears before `<TargetFramework>`/`<TargetFrameworks>`, move `<Version>` to any valid location after framework tags while preserving indentation/content.
16. Inspect the existing entries and reorder dated entries from oldest to newest, so newer entries appear below older entries. Move each entry together with all of its detail lines.
17. Preserve the relative order of entries with the same date unless their actual sequence is known. Add a new same-date entry after existing entries for that date.
18. Preserve undated legacy entries and their relative order; do not attach them to unrelated dated entries or invent dates. If their chronological position cannot be established reliably, report them for manual review.
19. When merging changes into an existing current-version block, use the date of the most recent included change and move the whole block to its chronological position.

If `<PackageReleaseNotes>` does not exist, create it under the first `<PropertyGroup>` and match surrounding indentation.

### 6) Synchronize Changed Localization Resources

For every resource family containing a changed `.resx` file in the scanner's repository-wide `changed_files` union:

1. Group files by the invariant resource filename after removing the culture suffix. For example, `AdminResource.resx`, `AdminResource.en.resx`, and `AdminResource.zh-CN.resx` belong to one family.
2. Treat the culture-neutral `.resx` file without a suffix as the canonical key set. Do not compare only the files changed in the working tree; include every sibling language file in that family.
3. Parse every family member as XML before editing. A malformed `.resx`, undeclared XML entity, or duplicate `<data name="...">` must stop the workflow and be reported.
4. Compare the complete `<data name="...">` key sets:
   - Every language file must contain every key in the canonical file.
   - Report and resolve extra keys in language files rather than silently ignoring them.
   - Preserve existing key order and surrounding metadata where possible.
5. For each missing key, add a translated `<value>` in every affected language file. Use the canonical value only as a temporary fallback when an approved translation is unavailable, and report such fallback values for follow-up; never leave an absent or empty resource value.
6. Check format placeholders (`{0}`, `{1}`, and so on) in every translation against the canonical value. Do not change placeholder counts or names.
7. Keep this synchronization limited to resource families present in the current change scope. Do not rewrite unrelated legacy localization gaps.
8. Include localization additions or corrections in the owning non-test project's `<PackageReleaseNotes>` when they change user-visible behavior.

### 7) Propagate Version Bumps To Referencing Projects

For all projects in `dependent_csprojs`, starting from every project in `dependency_roots`:

1. Update version with passive bump policy (`patch` unless explicit override).
2. Append a passive release note item:
   - `[YYYY-MM-DD] vX.Y.Z Dependency update from <project-name> to <source-version>`
3. If a dependent project lacks `<Version>`, create it under the first `<PropertyGroup>` before writing release notes.
4. Continue recursively for projects referencing those projects.

Process the union of dependency layers from all direct roots, from nearest dependents to farthest dependents, and avoid cycles with a visited set. Do not calculate dependents from an unrelated `primary_csproj` when other projects are the actual changed roots.

### 8) Validate Before Finish

Validate:

1. Every eligible file in `changed_cs_files` (after applying special skip rules) contains a valid changelog block.
2. Every changed `.props` file is mapped to all direct and transitive importing projects in `changed_props_importers`.
3. Every non-test `.csproj` in `changed_csprojs` (including `.props` importers) has updated version/release notes for current window.
4. All recursive dependents from every `dependency_roots` project are covered.
5. In every edited `.csproj`, `<Version>` is located after `<TargetFramework>` or `<TargetFrameworks>`.
6. In every edited `.csproj`, `<PackageReleaseNotes>` is located after `<Version>`.
7. In every edited `.csproj`, lines appended to `<PackageReleaseNotes>` use the same indentation as the previous note line.
8. In every edited `.csproj`, `<PackageReleaseNotes>` contains no blank line.
9. In every edited `.csproj`, resulting `<Version>` is not lower than its pre-update `<Version>`.
10. All commits in `comparison_base..HEAD` are reflected by updated files/projects in this workflow.
11. For every edited `.cs` file in this run, its mapped `.csproj` has a release-note merge/update in current window version block.
12. In every edited `.csproj`, dated release-note blocks are ordered from oldest to newest, and each block retains its original detail lines.
13. No test project's `<Version>` was changed, added, or removed; any reordered existing test-project notes retain their content.
14. No auto-generated file under `Domain/Migrations/<DatabaseName>/` received a new changelog header, while every non-test project containing such a change has a current-window `<PackageReleaseNotes>` update.
15. Every changed `.resx` family has been discovered from the repository-wide change union and checked against its culture-neutral canonical file.
16. Every changed `.resx` family member parses as XML and contains the same complete `<data name="...">` key set, with no duplicate keys.
17. Every localized value added or changed preserves the canonical resource's format placeholders; any temporary fallback translation is explicitly reported.
18. Localization changes are reflected in the owning non-test project's current-window release-note block when user-visible behavior changed.
19. Optional: run project build/tests before commit.

## Learnings

- `<PackageReleaseNotes>` is chronological history: older entries belong above newer entries. Preserve complete entry blocks and avoid guessing dates for undated legacy notes.
- Test projects are not published, so their existing version metadata must be left untouched and missing versions must not be added.
- Auto-generated files under `Domain/Migrations/<DatabaseName>/` are regenerated by EF and must not receive changelog headers. Their schema or migration changes still update the containing project's version and `<PackageReleaseNotes>`.

## Suggested Command Sequence

```bash
# 1) Scan baseline and impact scope
python3 scripts/senparc_version_scan.py --root <repo-root> --project <project-path> > /tmp/senparc-version-scan.json

# 2) Inspect merge-base baseline
jq -r '.comparison_base.branch_ref, .comparison_base.commit, .comparison_range' /tmp/senparc-version-scan.json

# 3) Inspect impacted C# files
jq -r '.changed_cs_files[].path' /tmp/senparc-version-scan.json

# 3.1) Optional: inspect only files under selected primary project directory
jq -r '.changed_cs_files_in_primary_project[].path' /tmp/senparc-version-scan.json

# 4) Inspect direct changed projects (all changed project-contained files plus .props importers)
jq -r '.changed_csprojs[]' /tmp/senparc-version-scan.json

# 4.1) Inspect mapping from all changed files to target .csproj
jq -r '.changed_csproj_to_files | to_entries[] | .key as $p | .value[] | "\($p)\t\(.)"' /tmp/senparc-version-scan.json

# 4.2) Inspect changed .cs files that require headers
jq -r '.changed_csproj_to_cs_files | to_entries[] | .key as $p | .value[] | "\($p)\t\(.path)"' /tmp/senparc-version-scan.json

# 4.2.1) Inspect generated migration files that skip headers but still update .csproj
jq -r '.skipped_migration_cs_files[]' /tmp/senparc-version-scan.json

# 4.3) Inspect changed .props files and all importing projects
jq -r '.changed_props_importers | to_entries[] | .key as $props | .value[] | "\($props)\t\(.)"' /tmp/senparc-version-scan.json

# 4.4) Inspect direct dependency roots (all changed projects + .props importers)
jq -r '.dependency_roots[]' /tmp/senparc-version-scan.json

# 5) Inspect passive dependent projects
jq -r '.dependent_csprojs[]' /tmp/senparc-version-scan.json

# 6) Inspect commits included in this update window
jq -r '.commit_summaries[] | "\(.date) \(.commit) \(.message)"' /tmp/senparc-version-scan.json
```
