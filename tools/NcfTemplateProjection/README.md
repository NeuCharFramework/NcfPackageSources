# NCF Template Projection

`NcfTemplateProjection` materializes the publishable NCF backend template from
the runnable `NcfWebAdminBaseline`.

The old `NcfWebAdminSyncTool` remains available for compatibility. This tool is
the deterministic workflow for new changes.

## Runtime requirements

NCF primarily runs on .NET 10. The projection and legacy synchronization tools
target `net10.0` so local projection and package generation use the same
runtime generation as the source solution and `NcfWebAdminBaseline`.

Verify the installed SDK before running the tools:

```bash
dotnet --version
```

For a first run, or when the NuGet cache is incomplete, restore and build the
source solution first:

```bash
dotnet restore src/NcfPackageSources.sln -p:Configuration=Release
dotnet build src/NcfPackageSources.sln \
  --configuration Release \
  --no-restore \
  -m:1 \
  -p:CompressionEnabled=false
```

Restore and build must use the same configuration. The template project is
disabled in the solution's default Debug configuration, so a default restore
followed by a Release build with `--no-restore` fails with `NETSDK1004` because
its `obj/project.assets.json` is missing.

Release builds place generated NCF/XNCF NuGet packages in `src/BuildOutPut/`
by default, so it can be configured as a local NuGet source. DLLs and other
build outputs remain in each project's `bin/` directory. Override the package
directory for `dotnet build` or `dotnet run` with
`-p:PackageOutputPath=/absolute/path/to/directory`.

## Commands

From the `NcfPackageSources` repository root:

```bash
tools/NcfTemplateProjection/run-template-projection.sh plan
tools/NcfTemplateProjection/run-template-projection.sh check
tools/NcfTemplateProjection/run-template-projection.sh generate
```

Do not use `sudo`. If the local script lacks execute permission, run
`chmod +x tools/NcfTemplateProjection/run-template-projection.sh` first, or
prefix the commands with `bash` instead.

The default target is the sibling repository:

```text
../NCF/src/back-end
```

Use `--target-root` to generate into a temporary checkout. Use
`--package-version-mode source` when the target will consume packages built
from the current source checkout through a private local feed.

To pack the current source projects before generation:

```bash
tools/NcfTemplateProjection/run-template-projection.sh generate \
  --package-version-mode source \
  --pack-local-packages
```

The packages are written to `tools/NcfTemplateProjection/local-feed/`.

When multiple projects match a package, source mode prefers the project in
`src/NcfPackageSources.sln`. If multiple candidates remain, it reports their
paths instead of choosing a version arbitrarily.

During `--pack-local-packages`, the tool prints timestamped progress messages.
It reports the start and completion of restore/build, completed projects,
warnings/errors, and the elapsed time for each external process. This makes a
long restore or build distinguishable from a stalled process while keeping
the complete process output available when a step fails.

If `GenerateDepsFile` reports that a `Microsoft.TemplateEngine.*.dll` is
missing, the global NuGet package cache is incomplete. Remove the affected
package version, run `dotnet restore src/NcfPackageSources.sln -p:Configuration=Release --force --no-cache`, and verify that
the package's `lib/netstandard2.0` DLL exists before building again.

Version changes are explicit:

```bash
# Preview the next patch version without writing files.
tools/NcfTemplateProjection/run-template-projection.sh plan \
  --version-bump patch

# Generate and update the configured Template version.
tools/NcfTemplateProjection/run-template-projection.sh generate \
  --version-bump patch
```

The version source of truth is:

```text
tools/NcfTemplateProjection/template-version.json
```

Generation requires the configured `src/NCF.Template.csproj` and updates its
version and content exclusions. A missing file is an error, not a successful
package update: restore the complete NCF checkout and verify
`--target-repository-root`. For an intentionally backend-only projection,
use a separate manifest with `"templateProjectPath": ""`. This opt-out does
not produce or validate a distributable template NuGet package.
Each successful generation writes a local JSON record under
`tools/NcfTemplateProjection/logs/`.

Local XNCF projects can be declared in `template-projection.json`:

```json
{
  "localProjects": [
    {
      "source": "src/Extensions/Example.Xncf.Module",
      "target": "Example.Xncf.Module",
      "projectFile": "Example.Xncf.Module.csproj",
      "solutionFolder": "XncfModules"
    }
  ]
}
```

The project tree is copied into the Template, its project file is generated,
and it is added to `NCF.sln` when it is not already present.

## Safety behavior

- `plan` never changes files.
- `check` never changes files and fails when generated content drifts.
- Both `generate` and `check` validate every backend `.csproj`, including
  preserved tools outside the solution. Project references must resolve
  inside the generated backend; unresolved source references are errors
  rather than silently removed dependencies.
- `sourceSolutionPath` rebuilds the target solution from the baseline,
  retaining solution folders and configurations but removing source-only
  projects and their GUID entries. Mapped projects missing from the baseline
  solution are added with Debug/Release configurations.
- `generate` refuses to overwrite a target repository with uncommitted changes.
- `--allow-dirty-target` is an explicit escape hatch and should only be used
  after reviewing the target diff.
- Files generated by a previous run can remain dirty relative to the target
  repository's Git HEAD. Review and commit those changes, or use
  `--allow-dirty-target` explicitly after confirming the diff is expected.
- `generate` removes owned target files absent from the source. Use `--no-prune`
  to keep them for an exceptional local test.
- `obsoleteTargetPaths` overrides preserved paths for retired tools. In
  particular, the obsolete .NET Core 3.1 `Tools/GenerateDbMigration` placeholder
  referenced the deleted `Senparc.ExtensionAreaTemplate` project and must not
  ship. Dirty orphan files remain protected and are reported.
- Projection state is written outside the Template under
  `tools/NcfTemplateProjection/state/`; the NCF Template does not contain
  internal projection metadata.

Project files are parsed as XML. Source project references are converted to
package references unless the manifest explicitly preserves or skips them.
Existing target package versions are retained by default; source versions are
used only with `--package-version-mode source`.
Keeping an older target package set while introducing newer source dependencies
can cause NuGet downgrade errors (`NU1605`). For a release aligned with the
current baseline, explicitly regenerate with `--package-version-mode source`
and verify public restore/build before publishing; do not suppress downgrade
errors or treat a successful local-feed build as release validation.

## Runtime artifacts and independent validation

Never copy workspace contents/history (`AIWorkspaces`, `AIWorkspaceVersions`),
Data Protection keys, `install-finished.txt`, databases, uploads, generated
packages, logs, temporary files, or IDE/build outputs from the developer's
running site. The manifest excludes known runtime paths from projection and
also adds its exclusions to the template packaging project, preventing files
created after projection from entering the NuGet package.

Exclusions do not delete existing target runtime data. Before publishing a
GitHub source archive, remove any previously tracked runtime artifacts from
the release checkout. In particular, never distribute Data Protection keys:
each installation must generate its own. Preserve live deployment keys
outside the template workflow; removing them invalidates protected data and
authentication cookies. Remove installation markers only from release
content, not from an already installed site.

A successful projection checks file/reference closure, not public package
availability or runtime compatibility. Before a release, generate into an
isolated complete NCF checkout, restore with an empty NuGet cache using only
public sources, build `src/back-end/NCF.sln`, and smoke-test `Senparc.Web`.
`--package-version-mode source` and `--pack-local-packages` are for source/local
feed verification; they do not prove a downloaded release can restore.

Tool regression tests:

```bash
dotnet build tools/NcfTemplateProjection
bash tools/NcfTemplateProjection/tests/source-package-versions.sh
bash tools/NcfTemplateProjection/tests/standalone-template.sh
```
