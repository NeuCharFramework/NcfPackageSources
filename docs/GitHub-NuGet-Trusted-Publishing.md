# 使用 GitHub Actions 发布 NuGet 包

当前仓库以 [GitHub Actions 发布工作流](../.github/workflows/nuget-publish.yml)
作为迁移后的 NuGet.org 发布入口。该流程使用 NuGet Trusted Publishing 和
GitHub OIDC。GitHub 发布路径不保存长期有效的 NuGet API Key；原
`azure-pipelines.yml` 保留原发布逻辑并同步主分支名称，作为切换后的 Plan B。

## 当前仓库状态

仓库内的发布条件已经具备：

- `.github/workflows/nuget-publish.yml` 已纳入 Git 版本控制，没有被
  `.gitignore` 忽略。
- Workflow 请求最小的 `contents: read` 权限；仅发布 Job 额外拥有
  `id-token: write`。
- Workflow 只推送 `Senparc.Ncf.*` 和 `Senparc.Xncf.*` 包，并使用
  `--skip-duplicate`。
- 发布使用受保护的 GitHub Environment `nuget-publish`。
- `azure-pipelines.yml` 跟随主分支 `main`，继续作为可恢复使用的 Plan B。
  切换期间不要让 GitHub 与 Azure DevOps Pipeline 同时发布。

仓库无法替管理员完成 NuGet.org Trusted Publishing Policy、GitHub
Environment、Secret 和 Repository Variable 的后台创建。首次切换时必须按
下面的步骤配置这些后台项。

## 工作流行为

| 触发方式 | 构建并生成包 | 发布到 NuGet.org |
| --- | --- | --- |
| Pull Request 合入 `main` 的目标检查 | 是 | 否 |
| Push 到 `main` | 是 | 仅当仓库变量 `ENABLE_GITHUB_NUGET_PUBLISH=true` |
| 手动运行 Actions，`publish=false` | 是 | 否 |
| 手动运行 Actions，`publish=true` | 是 | 是，且经过 Environment 审批 |

构建步骤以 Release 配置构建 `src/NcfPackageSources.sln`，把
`.nupkg` 汇总到构建产物目录，并逐个核验所有启用了
`GeneratePackageOnBuild=true` 的项目。Workflow 还会明确检查关键抽象包和
Installer 包是否生成，然后上传构建产物供人工检查。

## 一、GitHub 后台配置

### 1. 配置 Environment

进入 GitHub 仓库：

1. 打开 **Settings → Environments**。
2. 选择已有的 `nuget-publish` Environment；如果不存在，则创建该名称的 Environment。
3. 建议配置以下保护规则：
   - **Required reviewers**：至少设置一个负责人，正式发布前必须审批。
   - 防止发起者自行审批：多人维护时建议启用。
   - **Deployment branches and tags**：限制为 `main`。
4. 在该 Environment 中创建 Secret：
   - Name：`NUGET_USER`
   - Value：NuGet.org 的**用户名（Profile name）**

`NUGET_USER` 不是电子邮箱，也不是 API Key。该 Secret 只用于
`NuGet/login` 识别 NuGet.org 账户；真正用于推送的短期 Key 由 OIDC
交换得到，有效期很短，不应保存。

主分支从 `master` 更名为 `main` 后，还需在 GitHub 后台检查 Environment 的
部署分支规则、Rulesets / Branch protection，以及引用分支名称的外部自动化。
若 Azure DevOps 使用 UI 覆盖 YAML 触发器或设置了默认分支，也需同步为 `main`；
作为备用的 Azure Pipeline 应继续保持自动触发停用，避免双重发布。
NuGet Trusted Publishing Policy 的仓库、Workflow File 和 Environment 未改变时，
无需因分支更名而修改该策略。

### 2. 创建可选的自动发布开关

首次验证时可以不创建下面的变量，先只使用手动发布。准备开放
`main` 推送后自动发布时：

1. 打开 **Settings → Secrets and variables → Actions → Variables**。
2. 新建 Repository variable：
   - Name：`ENABLE_GITHUB_NUGET_PUBLISH`
   - Value：`true`

将值改为 `false` 或删除变量即可立即停止自动发布。手动运行时选择
`publish=true` 不依赖此变量，但仍受 Environment 审批控制。

### 3. 保持 Actions 权限

进入 **Settings → Actions → General → Workflow permissions**，保证仓库允许
GitHub Actions 运行。Workflow 已自行声明最小权限，不需要给工作流全局写权限。

## 二、NuGet.org 后台配置

首次配置或迁移账户时执行：

1. 使用拥有这些包发布权限的账户登录 <https://www.nuget.org/>。
2. 点击右上角用户名，进入 **Trusted Publishing**。
3. 选择 **Add new policy**。
4. Policy Owner 选择实际拥有这些包的个人用户或组织。
5. 按下表填写 GitHub 策略：

| 字段 | 值 |
| --- | --- |
| Repository Owner | `NeuCharFramework` |
| Repository | `NcfPackageSources` |
| Workflow File | `nuget-publish.yml` |
| Environment | `nuget-publish` |

Workflow File 只填写文件名，不要填写 `.github/workflows/` 路径。
Environment 必须与 GitHub Job 和 Trusted Publishing Policy 完全一致。

### 配置 Policy Scopes

使用尽可能小的包范围。建议配置允许：

- `Senparc.Ncf.*`
- `Senparc.Xncf.*`

如 NuGet.org UI 要求逐项填写，请确认当前账户对这些包拥有相应权限，并至少
允许：

- 发布新包；
- 发布已有包的新版本。

不要授予与此仓库无关的包前缀。NuGet.org 只允许发布不存在的新版本，已经
发布的版本不能覆盖。

### 私有仓库或首个策略

GitHub 仓库被 NuGet 识别前，新策略可能处于最长 7 天的临时激活状态。必须在
窗口内完成一次成功发布，使 NuGet 记录稳定的 GitHub 仓库与所有者身份。
若窗口过期，可在 NuGet.org 后台重新启动激活窗口后重试。

## 三、首次验证与切换

按以下顺序执行，不要直接开启自动发布：

1. 提交并合入本次 Workflow 和文档改动。
2. 在 GitHub **Actions → Build and publish NuGet packages** 中点击
   **Run workflow**。
3. Branch 选择 `main`，`publish` 保持 `false`。
4. 确认 Build 成功，并下载 `nuget-packages-*` artifact。
5. 检查包版本、依赖、README、图标、程序集及静态/嵌入资源。
6. 再次手动运行 Workflow，将 `publish` 设置为 `true`。
7. 在 Environment 审批等待时，确认提交、版本和包产物无误，然后批准。
8. 在 NuGet.org 搜索被更新的包，确认版本、所有者和包内容。
9. 确认成功后再将
   `ENABLE_GITHUB_NUGET_PUBLISH` 设置为 `true`。
10. 在 Azure DevOps 后台停用原发布 Pipeline 的自动触发。保留
    `azure-pipelines.yml`、变量组和历史记录，以便失败时快速回退。

NuGet 包版本不可覆盖。如果首次推送部分失败，先修复原因，再提升受影响包的
版本后重试；不要重复使用已经成功发布的版本。

## 日常发布

1. 更新需要发布项目的版本和 `PackageReleaseNotes`。
2. 确认所有待发布项目及必要抽象项目仍位于
   `src/NcfPackageSources.sln`，且 Release 映射允许构建。
3. 创建 PR，等待 GitHub Actions 的构建校验。
4. 合入 `main`。
5. 根据发布策略：
   - 自动发布开启时，`main` push 会触发发布；
   - 未开启自动发布时，手动运行 Workflow 并将 `publish=true`。
6. 在 Actions 的 Environment 部署记录和 NuGet.org 中核对最终结果。

## 故障排查

| 现象 | 检查项 |
| --- | --- |
| Publish Job 未运行 | 检查事件类型、`publish` 输入以及 `ENABLE_GITHUB_NUGET_PUBLISH` |
| 等待批准 | 在 Actions 的 Environment deployment 中完成审批 |
| OIDC/401/403 | 核对 `NUGET_USER`、Policy Owner、Repository Owner/Repository/Workflow/Environment |
| 包范围拒绝 | 核对 Trusted Publishing Policy Scopes 是否包含实际 Package ID |
| 409 或 `already exists` | 版本已发布；提高版本后重新构建，不要尝试覆盖 |
| 缺少 `.nupkg` | 检查项目是否在解决方案中，以及 Release 下 `GeneratePackageOnBuild` 是否为 `true` |
| `NETSDK1004` / 缺少 `project.assets.json` | 还原与构建必须使用相同配置；Release 构建前执行 `dotnet restore src/NcfPackageSources.sln -p:Configuration=Release`，避免跳过仅在 Release 启用的模板项目 |
| GitHub 和 Azure 同时运行 | 在 GitHub 与 NuGet.org 配置完成并验证后，在 Azure DevOps 后台停用原 Pipeline 自动触发，不能让两条链路同时发布 |

## 回滚

1. 将 `ENABLE_GITHUB_NUGET_PUBLISH` 改为 `false` 或删除。
2. 手动运行 Workflow 时也将 `publish` 保持为 `false`。
3. 修复 Environment、Trusted Publishing Policy、包范围或版本配置。
4. 若需恢复 Plan B，在 Azure DevOps 后台重新启用原 Pipeline，并确认原有
   Library 变量组与 Service/Agent 权限仍有效。不要修改仓库中的 API Key
   发布配置，也不要让 Azure 与 GitHub 同时启用。
5. 验证修复后使用一个尚未发布的新版本重新发布。

## 安全要求

- 不提交 NuGet API Key、GitHub OIDC Token 或其他部署凭据。
- 不在日志中打印 `NUGET_API_KEY` 或 `NuGet/login` 的输出。
- 保留 `nuget-publish` 审批和部署分支限制。
- Trusted Publishing Scope 只覆盖当前仓库拥有的包前缀。
- 构建成功只代表包生成成功，不代表 NuGet.org 已经接受并可供下载。

官方参考：

- [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)
- [NuGet/login Action](https://github.com/NuGet/login)
- [GitHub deployment environments](https://docs.github.com/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments)
