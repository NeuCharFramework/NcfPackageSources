# NcfWebAdminSyncTool

`NcfWebAdminSyncTool` 是用于将 NCF Web Admin 标准基线同步到打包项目的兼容
性控制台工具。它可以同步：

1. 将 `NcfWebAdminBaseline` 同步到 NCF 模板项目的
   `src/back-end` 目录。
2. 将 `NcfWebAdminBaseline/Template_OrgName.Xncf.Template_XncfName`
   下的 XNCF 模板母版同步到
   `src/Extensions/Senparc.Xncf.XncfBuilder/Senparc.Xncf.XncfBuilder.Template/templates/template1`。

新的修改建议优先使用确定性的
[`NcfTemplateProjection`](../../NcfTemplateProjection) 工具链。本工具保留用于
兼容原有同步流程。

## 使用条件

- .NET 8 SDK。
- 当前 `NcfPackageSources` 仓库。
- 仓库 `tools` 目录下的 `NcfWebAdminBaseline`。
- 使用普通同步模式时，还需要同级的 `NCF` 仓库：

  ```text
  NeuCharFramework/
  ├── NCF/
  └── NcfPackageSources/
  ```

工具会根据编译后可执行文件的位置反推上述路径。请从源码目录运行，或使用
`dotnet run`；不要把编译后的可执行文件移动到无关目录后运行。

## 运行

在 `NcfPackageSources` 仓库根目录执行：

```bash
dotnet run --project tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj
```

也可以先构建，再运行生成的可执行文件：

```bash
dotnet build tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj
tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/bin/Debug/net8.0/NcfWebAdminSyncTool
```

工具会先检查模板源目录是否存在。普通模式还会检查 NCF 目标目录是否存在。
随后先处理 XNCF 模板目录（如果该目录存在），再执行基线到 NCF 的目录同步。

## 命令行选项

选项可以组合使用：

| 选项 | 说明 |
|---|---|
| `--lang en` 或 `--lang=english` | 使用英文控制台消息。 |
| `--lang zh`、`--lang cn` 或 `--lang=chinese` | 使用中文控制台消息。 |
| `-l zh` | `--lang zh` 的简写。 |
| `--template-only` | 只同步 XNCF 模板母版；此模式不要求同级 `NCF` 仓库。 |
| `--non-interactive` | 不询问冲突处理；内容相同的文件更新时间戳，内容不同的文件使用源文件覆盖目标文件。 |
| `--yes` | `--non-interactive` 的别名。 |

示例：

```bash
# 使用中文，仅同步模板母版
dotnet run --project tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj -- \
  --lang zh --template-only

# 使用默认英文消息执行非交互式同步
dotnet run --project tools/NcfWebAdminSyncTool/NcfWebAdminSyncTool/NcfWebAdminSyncTool.csproj -- \
  --non-interactive
```

交互式终端中未指定语言时，工具会询问使用英文（`E`，默认）还是中文（`Z`）。
当标准输入被重定向时，工具会自动使用英文。

## 冲突处理

如果两个目录中存在同名文件，工具会在文件大小相同时使用 MD5 摘要比较内容。

### 内容相同但时间戳不同

当目标文件的修改时间晚于源文件时，工具会询问：

- `U`：将目标文件时间戳更新为源文件时间戳。
- `N`：跳过当前文件。
- `C`：启用 Cover-All，后续同类情况均更新时间戳。
- `A`：选择一次 `U` 或 `N`，后续同类情况自动执行相同选择。

当源文件时间戳较新且内容相同时，工具会自动更新目标文件时间戳。

### 内容不同

工具会显示有限范围的逐行差异，并询问：

- `Y`：使用源文件覆盖目标文件。
- `R`：使用目标文件覆盖源文件（反向同步）。
- `N`：跳过当前文件。
- `C`：启用 Cover-All，后续内容不同的文件均由源文件覆盖到目标文件。

选择 `Y`、`R`、`C`、`--non-interactive` 或 `--yes` 前，请检查输出的差异。
反向同步会修改 `NcfWebAdminBaseline` 中的文件，并不是只读比较。

## 基线同步的排除项

基线同步会跳过：

- 文件夹：`bin`、`obj`、`SenparcTraceLog`、`logs`、`.git`、`.vs`、`NcfFiles`。
- 文件：`launchSettings.json`、`NcfWebAdminBaseline.sln`。
- 扩展名：`.csproj`、`.user`、`.DS_Store`、`.Development.config`。
- 隐藏文件。
- 文件名中包含 `-backup-` 的解决方案文件。
- 相对路径中包含以下内容的文件：
  `App_Data/Senparc.Xncf.AIKernel` 或
  `App_Data/Senparc.Xncf.Installer`。

模板同步使用更小的排除范围，会跳过 `bin`、`obj`、`.vs`、`.user`、`.DS_Store`
以及隐藏文件。

## 模板专用处理

同步 XNCF 模板母版中的 `Register.cs` 时，工具会把示例模块值替换为模板占位符：

- 示例 UID 替换为 `Template_Guid`。
- 示例版本替换为 `Template_Version`。

其他模板文件会被复制，并保留源文件的最后修改时间。目标目录不存在时会自动创建。

## 故障排查

### 源目录不存在

确认以下目录存在：

```text
NcfPackageSources/tools/NcfWebAdminBaseline
```

### 目标目录不存在

普通同步模式需要将 NCF 模板仓库克隆为同级目录：

```text
NeuCharFramework/NCF/src/back-end
```

如果只需要更新 XNCF 模板母版，可以使用 `--template-only`。

### 工具即将覆盖文件

请先检查控制台显示的差异。可以使用 `N` 跳过当前文件，或在选择 Cover-All
及非交互模式前终止进程。同步前请先提交或暂存工作区中与本次同步无关的修改。

## 相关文档

- [`NcfTemplateProjection/README.cn.md`](../../NcfTemplateProjection/README.cn.md) —
  推荐的确定性投影工具链。
- [`NcfWebAdminBaseline`](../../NcfWebAdminBaseline) — 源基线。
- [`tools/README.cn.md`](../../README.cn.md) — 工具索引。
