# NCF Template 投影工具

`NcfTemplateProjection` 用于把可运行的 `NcfWebAdminBaseline` 投影为可发布的
NCF 后端 Template 内容。

旧的 `NcfWebAdminSyncTool` 仍然保留，作为兼容入口。新的修改应优先使用这个
确定性工具链。

## 运行环境

NCF 当前主要使用 .NET 10。投影工具和旧版同步工具也统一以 `net10.0` 构建，
因此运行前请确认已安装 .NET 10 SDK：

```bash
dotnet --version
```

源码解决方案、`NcfWebAdminBaseline` 以及工具链应使用同一代 .NET SDK。不要用
`.NET 8` SDK 运行本工具后再用 `.NET 10` 构建源码包，以免出现不一致的还原、
生成资产或运行时行为。

首次运行或 NuGet 缓存不完整时，先执行：

```bash
dotnet restore src/NcfPackageSources.sln -p:Configuration=Release
dotnet build src/NcfPackageSources.sln \
  --configuration Release \
  --no-restore \
  -m:1 \
  -p:CompressionEnabled=false
```

还原和构建必须使用相同配置。模板项目未在解决方案默认的 Debug 配置中启用，
仅执行默认还原后再以 Release 和 `--no-restore` 构建，会因缺少
`obj/project.assets.json` 而出现 `NETSDK1004`。

Release 构建默认将生成的 NCF/XNCF NuGet 包集中写入 `src/BuildOutPut/`，
可将该目录配置为本地 NuGet 源；DLL 等编译产物仍位于各项目的 `bin/`。
需要更改包目录时，可在 `dotnet build` 或 `dotnet run` 中传入
`-p:PackageOutputPath=/绝对路径/到/目录`。

## 命令

在 `NcfPackageSources` 仓库根目录执行：

```bash
tools/NcfTemplateProjection/run-template-projection.sh plan
tools/NcfTemplateProjection/run-template-projection.sh check
tools/NcfTemplateProjection/run-template-projection.sh generate
```

无需使用 `sudo`。如果本地脚本缺少可执行权限，可以先执行
`chmod +x tools/NcfTemplateProjection/run-template-projection.sh`，或者将上述命令
改为以 `bash tools/NcfTemplateProjection/run-template-projection.sh` 开头。

默认目标为同级仓库：

```text
../NCF/src/back-end
```

可以使用 `--target-root` 投影到临时目录。若目标使用当前源码通过私有本地
NuGet feed 构建的包，请使用：

```bash
tools/NcfTemplateProjection/run-template-projection.sh generate \
  --package-version-mode source
```

如果需要在投影前先生成当前源码对应的本地 NuGet 包：

```bash
tools/NcfTemplateProjection/run-template-projection.sh generate \
  --package-version-mode source \
  --pack-local-packages
```

生成的包会写入 `tools/NcfTemplateProjection/local-feed/`。

执行 `--pack-local-packages` 时，工具会输出带时间戳的关键进度，包括还原/构建
开始与结束、已完成的项目、警告/错误以及每个外部进程的耗时。这样可以判断长时间
等待是在正常还原或编译，还是进程确实停止；步骤失败时仍会保留完整进程输出。

该选项使用 `dotnet build --configuration Release --no-restore` 生成当前源码包，
并关闭静态 Web Assets 压缩的中间产物生成，再按投影引用复制精确版本的 `.nupkg`
到本地 feed。这样可以避免再次执行 `dotnet pack` 时重新计算跨项目静态资源而产生
重复目标路径。源码模式还会将历史包名 `Senparc.Xncf.NeuChar` 规范化为
当前的 `Senparc.Xncf.NeuCharChat`，不会复制旧的 stale artifact；它不会修改数据库，
也不会生成或执行 Migration。

源码模式遇到同名项目时，优先使用 `src/NcfPackageSources.sln` 中的项目版本；
若仍有多个候选项目，工具会报错并列出路径，不会随机选择版本。

如果看到 `Microsoft.TemplateEngine.*.dll` 不存在或
`GenerateDepsFile` 失败，通常是全局 NuGet 缓存目录不完整。删除对应的损坏包
缓存目录后重新执行 `dotnet restore src/NcfPackageSources.sln -p:Configuration=Release`，确认包目录中的
`lib/netstandard2.0` 文件实际存在，再重新运行上述构建命令。

## 安全行为

- `plan` 只输出计划，不修改文件。
- `check` 只检查差异，发现投影漂移时返回失败。
- `generate` 和 `check` 检查后端所有 `.csproj`，包括不在解决方案内、但被保留的
  工具项目。项目引用必须存在且位于生成的后端目录内；未解析的源码引用会报错，
  不再静默删除依赖。
- `sourceSolutionPath` 从基线重建目标解决方案，保留解决方案文件夹和配置，
  移除仅供源码使用的项目及其 GUID 配置；清单中未被基线解决方案包含的项目会以
  Debug/Release 配置加入。
- `generate` 默认拒绝覆盖存在未提交修改的目标仓库。
- `--allow-dirty-target` 是显式的强制选项，使用前必须先检查目标差异。
- 如果上一次 `generate` 已经按预期修改了目标仓库，后续运行仍可能因这些文件
  相对目标仓库 Git HEAD 尚未提交而被判定为 dirty。请先审查并提交这些修改，
  或在确认差异安全后显式使用 `--allow-dirty-target`。
- `generate` 默认会删除投影所有权范围内、但源目录已经不存在的文件。
  如需保留这些文件，可使用 `--no-prune`。
- `obsoleteTargetPaths` 可以明确清理保留目录内的过期工具。旧版
  `Tools/GenerateDbMigration` 只是 .NET Core 3.1 占位程序，仍引用已删除的
  `Senparc.ExtensionAreaTemplate`，不应发布。存在未提交修改的孤立文件仍会受保护并报告。
- 投影状态写入 Template 之外的 `tools/NcfTemplateProjection/state/`；
  NCF Template 不再包含内部投影元数据。

项目文件使用 XML 解析，不使用字符串替换。除非清单明确保留或跳过，源码项目
引用会转换为 NuGet 包引用。默认保留目标项目当前的包版本；只有使用
`--package-version-mode source` 时才使用源码项目版本。
保留旧目标包版本的同时引入新源码依赖，可能导致 NuGet 包降级错误（`NU1605`）。
发布与当前基线一致的版本时，应显式使用 `--package-version-mode source`
重新生成，并验证公共源还原和构建；不要屏蔽包降级错误，也不要把本地 feed
构建成功当作发布验证。

版本递增必须显式指定：

```bash
# 只查看下一个补丁版本，不写入文件。
tools/NcfTemplateProjection/run-template-projection.sh plan \
  --version-bump patch

# 生成并更新配置中的 Template 版本。
tools/NcfTemplateProjection/run-template-projection.sh generate \
  --version-bump patch
```

版本权威配置为：

```text
tools/NcfTemplateProjection/template-version.json
```

生成流程要求配置的 `src/NCF.Template.csproj` 存在，并更新其版本和内容排除规则。
文件缺失会报错，而不是视为打包项目更新成功：请恢复完整 NCF 仓库，并检查
`--target-repository-root`。如果有意只投影后端，可使用单独的清单，将
`"templateProjectPath"` 设为空字符串；此模式不生成、也不验证可分发的模板 NuGet 包。
每次成功生成都会在
`tools/NcfTemplateProjection/logs/` 下写入本地 JSON 日志。

本地 XNCF 项目可以在 `template-projection.json` 中声明：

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

工具会把该项目目录复制到 Template，生成项目文件，并在项目尚未加入时自动
加入 `NCF.sln`。

## 运行时文件和独立环境验证

不要同步开发站点运行产生的工作区及历史（`AIWorkspaces`、`AIWorkspaceVersions`）、
Data Protection 密钥、`install-finished.txt`、数据库、上传文件、生成的安装包、
日志、临时文件以及 IDE/构建产物。清单排除已知运行时路径，并将排除规则写入模板
打包项目，防止投影完成后新产生的运行时文件进入 NuGet 包。

排除规则不会删除目标目录已经存在的运行时数据。发布 GitHub Source code 压缩包前，
需要从发布分支移除以前已跟踪的运行时文件。尤其不能分发 Data Protection 密钥：
每套安装应自行生成。实际部署的密钥需要独立持久化，不能作为模板清理对象，
删除会导致受保护数据和登录 Cookie 失效。安装标记也只应从发布内容移除，
不要删除已安装站点的标记。

投影成功仅表示文件和项目引用闭合，不代表所需 NuGet 版本均已公开发布或运行兼容。
发布前应在隔离的完整 NCF 副本中投影，用空 NuGet 缓存和公共源还原，
构建 `src/back-end/NCF.sln`，再启动 `Senparc.Web` 做冒烟验证。
`--package-version-mode source` 和 `--pack-local-packages` 只适合源码/本地 feed
验证，不能作为下载版本可独立还原的依据。

工具回归测试：

```bash
dotnet build tools/NcfTemplateProjection
bash tools/NcfTemplateProjection/tests/source-package-versions.sh
bash tools/NcfTemplateProjection/tests/standalone-template.sh
```
