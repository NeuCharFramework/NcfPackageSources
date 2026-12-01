# NCF Template Projection

`NcfTemplateProjection` materializes the publishable NCF backend template from
the runnable `NcfWebAdminBaseline`.

The old `NcfWebAdminSyncTool` remains available for compatibility. This tool is
the deterministic workflow for new changes.

## Commands

From the `NcfPackageSources` repository root:

```bash
tools/NcfTemplateProjection/run-template-projection.sh plan
tools/NcfTemplateProjection/run-template-projection.sh check
tools/NcfTemplateProjection/run-template-projection.sh generate
```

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

When the NCF repository is available and clean, generation also updates
`src/NCF.Template.csproj`. Each successful generation writes a local JSON
record under `tools/NcfTemplateProjection/logs/`.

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
- `generate` refuses to overwrite a target repository with uncommitted changes.
- `--allow-dirty-target` is an explicit escape hatch and should only be used
  after reviewing the target diff.
- `generate` removes owned target files absent from the source. Use `--no-prune`
  to keep them for an exceptional local test.
- Projection state is written outside the Template under
  `tools/NcfTemplateProjection/state/`; the NCF Template does not contain
  internal projection metadata.

Project files are parsed as XML. Source project references are converted to
package references unless the manifest explicitly preserves or skips them.
Existing target package versions are retained by default; source versions are
used only with `--package-version-mode source`.
