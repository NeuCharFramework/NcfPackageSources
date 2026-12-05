# NcfWebAdminSyncTool

`NcfWebAdminSyncTool` is a compatibility console tool for synchronizing the
NCF Web Admin baseline with the packaging repositories. It can synchronize:

1. `NcfWebAdminBaseline` to the NCF template repository's
   `src/back-end` directory.
2. The XNCF template master from
   `NcfWebAdminBaseline/Template_OrgName.Xncf.Template_XncfName` to
   `src/Extensions/Senparc.Xncf.XncfBuilder/Senparc.Xncf.XncfBuilder.Template/templates/template1`.

For new changes, prefer the deterministic
[`NcfTemplateProjection`](../../NcfTemplateProjection) workflow. This tool is
kept for compatibility with the earlier synchronization process.

## Requirements

- .NET 8 SDK.
- This repository (`NcfPackageSources`).
- The `NcfWebAdminBaseline` directory under the repository's `tools` directory.
- For the normal synchronization mode, the sibling `NCF` repository:

  ```text
  NeuCharFramework/
  ├── NCF/
  └── NcfPackageSources/
  ```

The tool derives these paths from the compiled executable location. Run it
from the source checkout or use `dotnet run`; do not move the compiled
executable to an unrelated directory.

## Running

From the `NcfPackageSources` repository root:

```bash
dotnet run --project tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj
```

You can also build first and run the generated executable:

```bash
dotnet build tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj
tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/bin/Debug/net8.0/NcfWebAdminSyncTool
```

The tool first checks whether the template source directory exists. In normal
mode it also checks whether the NCF target directory exists. It then processes
the XNCF template directory, when present, followed by the baseline-to-NCF
directory synchronization.

## Command-line options

Options may be combined:

| Option | Description |
|---|---|
| `--lang en` or `--lang=english` | Use English console messages. |
| `--lang zh`, `--lang cn`, or `--lang=chinese` | Use Chinese console messages. |
| `-l zh` | Short form of `--lang zh`. |
| `--template-only` | Synchronize only the XNCF template master. The `NCF` sibling repository is not required in this mode. |
| `--non-interactive` | Do not ask for conflict decisions. Update timestamps for identical files and overwrite differing target files from source. |
| `--yes` | Alias for `--non-interactive`. |

Examples:

```bash
# Chinese template-only synchronization
dotnet run --project tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj -- \
  --lang zh --template-only

# Non-interactive synchronization using the default English messages
dotnet run --project tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj -- \
  --non-interactive
```

When no language option is supplied in an interactive terminal, the tool
prompts for English (`E`, the default) or Chinese (`Z`). When standard input is
redirected, English is selected automatically.

## Conflict handling

For a file that exists in both trees, the tool compares file content using an
MD5 digest when file sizes match.

### Same content, different timestamps

If the target timestamp is newer, the tool prompts:

- `U`: update the target timestamp to match the source.
- `N`: skip the file.
- `C`: enable Cover-All and update timestamps for subsequent similar cases.
- `A`: choose `U` or `N` once and apply that choice to subsequent similar cases.

If the source timestamp is newer, the target timestamp is updated
automatically because the content is already identical.

### Different content

The tool prints a bounded, line-oriented comparison and prompts:

- `Y`: overwrite the target with the source.
- `R`: overwrite the source with the target (reverse sync).
- `N`: skip the file.
- `C`: enable Cover-All and overwrite subsequent differing files from source to
  target.

Review the displayed diff before using `Y`, `R`, `C`, `--non-interactive`, or
`--yes`. Reverse sync changes files in `NcfWebAdminBaseline`; it is not a
read-only comparison.

## Files excluded from baseline synchronization

The baseline synchronization skips:

- Folders: `bin`, `obj`, `SenparcTraceLog`, `logs`, `.git`, `.vs`, `NcfFiles`.
- Files: `launchSettings.json`, `NcfWebAdminBaseline.sln`.
- Extensions: `.csproj`, `.user`, `.DS_Store`, `.Development.config`.
- Hidden files.
- Solution file names containing `-backup-`.
- Relative paths containing:
  `App_Data/Senparc.Xncf.AIKernel` or
  `App_Data/Senparc.Xncf.Installer`.

Template synchronization uses a smaller ignore set and skips `bin`, `obj`,
`.vs`, `.user`, `.DS_Store`, and hidden files.

## Template-specific behavior

When copying `Register.cs` in the XNCF template master, the tool replaces the
sample module values with template placeholders:

- The sample UID becomes `Template_Guid`.
- The sample version becomes `Template_Version`.

Other template files are copied while preserving the source last-write time.
Missing destination directories are created automatically.

## Troubleshooting

### Source directory does not exist

Check that this directory exists:

```text
NcfPackageSources/tools/NcfWebAdminBaseline
```

### Target directory does not exist

For normal synchronization, clone the NCF template repository as a sibling:

```text
NeuCharFramework/NCF/src/back-end
```

Use `--template-only` if only the XNCF template master needs to be updated.

### The tool is about to overwrite files

Stop and inspect the printed comparison. Use `N` to skip a file, or terminate
the process before selecting a Cover-All or non-interactive option. Commit or
stash unrelated working-tree changes before synchronizing.

## Related documentation

- [`NcfTemplateProjection/README.md`](../../NcfTemplateProjection/README.md) —
  preferred deterministic projection workflow.
- [`NcfWebAdminBaseline`](../../NcfWebAdminBaseline) — source baseline.
- [`tools/README.md`](../../README.md) — tool index.
