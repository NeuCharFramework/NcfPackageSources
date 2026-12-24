# WeixinManager 公众号业务管理系统 SPEC

状态：Draft（开发前确认基线）  
日期：2026-12-24  
范围：`Senparc.Xncf.WeixinManager` 的微信公众号（Official Account）能力

## 1. 目标与非目标

### 1.1 目标

WeixinManager 的目标不是提供一组“点击按钮调用微信接口”的调试页面，而是提供可持续运营的公众号业务管理系统：

- 账号、接入、权限和凭据可管理；
- 内容、用户、互动、入口和数据形成可追踪的业务闭环；
- 每个远程操作都有本地业务状态、失败原因、重试方式和审计记录；
- 页面使用 NCF 统一后台风格，支持明亮、暗色和跟随系统主题；
- SDK 只在网关和应用服务层使用，页面不直接依赖 Senparc.Weixin DTO；
- 多公众号并行管理，所有业务数据按公众号隔离。

### 1.2 非目标

以下内容不作为普通运营页面的主流程：

- 把所有 SDK 方法自动生成成表单；
- 在页面中直接编辑任意 JSON 并提交到微信；
- 在页面中显示 AppSecret、Token、EncodingAESKey、AccessToken 等敏感值；
- 在第一阶段同时实现小程序、企业微信、开放平台和微信支付；
- 用微信远程数据替代本地业务数据和操作记录。

API 能力矩阵仍然保留，用于研发排期、SDK 差异和能力缺口诊断；它不是产品菜单，也不是完成度的唯一指标。

## 2. 当前实现评估

### 2.1 已有能力

| 业务域 | 当前实现 | 结论 |
| --- | --- | --- |
| 公众号账号 | `MpAccount` 列表、编辑、删除、AccessToken 注册和验证 | 已有基础，但凭据仍在旧实体和 DTO 中以明文语义流转，需要先收口 |
| 统一平台配置 | `WeixinPlatformAccount` 支持 Data Protection、启停、连通性检查 | 可作为其他平台配置基础；当前按平台类型限制一条记录，不适合作为多公众号业务账号唯一模型 |
| 用户 | 用户分页、批量同步、删除、基础资料和标签关系 | 已有数据基础，缺少搜索、详情、标签运营、分群和可恢复同步任务 |
| 标签 | `UserTag`、用户标签关系、同步逻辑 | 已有持久化和同步，缺少独立标签管理和批量运营界面 |
| 自定义菜单 | 可读取、可视化编辑、发布、删除，保留 JSON 编辑区 | 属于远程接口薄封装；缺少本地版本、草稿、预览、发布记录、回滚和条件菜单管理 |
| 草稿 | 可读取、创建、删除远程草稿，正文为原始 HTML | 只能验证接口；缺少素材库、文章编辑、审核、发布和本地状态 |
| OAuth | 可生成授权地址、兑换 Code、读取用户信息 | 更像 OAuth 调试工具；缺少应用配置、授权记录和业务用户绑定 |
| Token 健康 | AccessToken、JsApiTicket、CardApiTicket 状态，启停和连通性 | 运维能力已具备，应归入账号接入中心 |
| 审计 | `WeixinAuditLog`、筛选和分页 | 基础设施已具备，目前覆盖的操作范围仍需扩展到所有写操作和远程任务 |
| 能力矩阵 | 按平台、风险、状态和 SDK 类别查看 | 适合研发/运维，不应替代业务管理菜单 |
| 个人微信 Bot | WeixinClaw 登录、会话、媒体和发送链路 | 独立于公众号业务，继续保持独立菜单和数据边界 |

### 2.2 SDK 能力规模与实际排期

当前能力种子来自 [WeixinCapabilitySeed.cs](../../src/Extensions/Senparc.Xncf.WeixinManager/Senparc.Xncf.WeixinManager/Domain/Capabilities/WeixinCapabilitySeed.cs)，目录状态由 [WeixinCapabilityCatalog.cs](../../src/Extensions/Senparc.Xncf.WeixinManager/Senparc.Xncf.WeixinManager/Domain/Capabilities/WeixinCapabilityCatalog.cs) 覆盖。

| 平台 | API 类别 | SDK 方法数 | 当前目录状态 | 本轮策略 |
| --- | ---: | ---: | --- | --- |
| 公众号 | 38 | 419 | 1 个 Partial，37 个 Planned | 以业务闭环排序，不按 38 个类逐个做页面 |
| 小程序 | 44 | 449 | Planned | 暂不进入公众号首轮 |
| 企业微信 | 59 | 866 | 1 个 Partial，58 个 Planned | 暂不进入公众号首轮 |
| 开放平台 | 32 | 305 | Planned | 在多账号/第三方托管边界明确后再做 |
| 微信支付 | 4 | 32 | Seed 能力存在；额外 TenPayV3 包被标记为 SDK Gap | 单独评审高风险支付域，不混入公众号运营首轮 |

公众号的 38 个 API 类别中，优先纳入业务设计的类别如下：

- 账号和入口：`Common`、`OAuth`、`QrCode`、`Url`；
- 用户运营：`User`、`UserTag`、`Groups`、`Scan`；
- 内容运营：`Media`、`Draft`、`FreePublish`；
- 互动运营：`AutoReply`、`Custom`、`CustomService`、`Template`、`GroupMessage`；
- 数据与反馈：`Analysis`、`Comment`；
- 后续高风险或行业能力：`Card`、`Invoice`、`MerChant.*`、`NonTaxPay`、`OneCode`、`Poi`、`WiFi`、`ShakeAround`、`MedicalAssistant`、`Express`、`ProductCard`、`CV.*`、`Wxa`。

这里的“类别”只表示 SDK 入口。是否开发，必须由一个可验收的业务用例、数据模型、权限和失败处理共同决定。

## 3. 总体架构

```text
后台页面 / AJAX / Local OHS
            |
            v
公众号应用服务（用例、权限、状态机、审计、事务）
            |
            +--> 公众号领域模型和本地仓储
            |
            +--> IOfficialAccountGateway
                       |
                       +--> AccessToken / 凭据保护 / 重试 / 限流
                       +--> Senparc.Weixin.MP SDK
```

约束：

1. `Areas` 只负责页面模型、输入校验和结果展示，不直接调用 SDK、仓储或 `DbContext`。
2. 每个远程调用通过 `IOfficialAccountGateway` 的强类型方法完成，统一处理账号选择、Token、微信错误码、超时、重试和审计。
3. 业务页面只接收应用层 DTO；SDK 的 `DraftModel`、`UserInfo`、`Menu` 等类型不得越过应用层边界。
4. 耗时操作（全量用户同步、素材同步、批量群发、数据拉取）进入任务模型，页面显示 `Pending/Running/Succeeded/Failed/Cancelled`，而不是等待一次 HTTP 请求完成。
5. 外部成功不等于本地成功：本地操作必须记录请求、结果摘要、远程标识、错误码和可重试性。
6. 仅在诊断页允许展示脱敏的请求/响应摘要；生产环境日志不得写入密钥、Token、Code 或完整用户敏感信息。

## 4. 账号和数据模型策略

### 4.1 公众号账号的权威模型

公众号支持多账号，因此不能直接复用当前“每个 `PlatformType` 只能有一条”的 `WeixinPlatformAccount` 约束作为公众号业务账号模型。

第一阶段采用以下策略：

- 保留 `MpAccount` 作为公众号业务聚合根，现有 `WeixinUser`、`UserTag` 等数据继续以 `MpAccountId` 关联；
- 为 `MpAccount` 增加受保护凭据字段、启用状态、接入状态和最近连通性信息；
- 旧的 `AppSecret`、`Token`、`EncodingAESKey` 字段进入迁移兼容期，迁移后不再向 DTO、页面或日志返回；
- 管理 DTO 改为“写入时可选填写、读取时只返回是否已配置”的语义；空值表示保留原密文，不表示清空；
- 统一配置 `WeixinPlatformAccount` 继续服务于平台级或非公众号配置，不再与公众号多账号列表混用；
- 对旧账号执行一次明确的迁移和校验，迁移失败必须阻止启用并在页面给出可操作错误。

后续若需要第三方托管、租户级授权或一个平台账号下挂载多个公众号，再引入独立的 `WeixinOfficialAccountCredential` 聚合，不在首个切片提前复制两套账号模型。

### 4.2 首轮本地实体

实体按垂直切片逐步增加，不一次性创建所有 SDK 对应表：

| 实体 | 用途 | 首次进入 |
| --- | --- | --- |
| `MpAccount`（增强） | 公众号身份、接入状态和受保护凭据 | 账号中心 |
| `WeixinMediaAsset` | 图片、图文封面、视频、音频等素材元数据和远程 media_id | 内容中心 |
| `WeixinArticle` / `WeixinArticleVersion` | 可编辑文章、版本、草稿和审核状态 | 内容中心 |
| `WeixinPublishRecord` | 发布任务、远程 media_id、结果、错误和重试 | 内容中心 |
| `WeixinMenuVersion` | 菜单本地草稿、发布版本、发布人和回滚依据 | 菜单中心 |
| `WeixinAutoReplyRule` | 关键词、事件、关注等自动回复规则 | 互动中心 |
| `WeixinMessageRecord` | 收发消息、处理状态、关联用户和规则 | 互动中心 |
| `WeixinQrCodeCampaign` | 渠道码、场景值、有效期、扫码统计 | 用户运营 |
| `WeixinAnalyticsSnapshot` | 按日保存可重算的数据快照 | 数据分析 |

已有 `WeixinUser`、`UserTag`、`WeixinAuditLog` 不重新建表；先补齐索引、同步游标、来源和任务关联字段。

## 5. 后台信息架构

`AreaPageMenuItem` 已支持 `Children`、`ParentId` 和递归菜单，可用于将当前平铺菜单改为以下多级目录。旧 URL 在迁移期保留跳转或别名。

```text
微信公众号
├─ 控制台
├─ 账号与接入
│  ├─ 公众号账号
│  ├─ 新增/编辑账号
│  ├─ 接入配置
│  └─ Token 与连通性
├─ 内容运营
│  ├─ 素材库
│  ├─ 文章管理
│  ├─ 草稿箱
│  ├─ 审核与发布
│  └─ 发布记录
├─ 用户运营
│  ├─ 用户列表
│  ├─ 用户详情
│  ├─ 标签管理
│  ├─ 分群与批量操作
│  └─ 渠道二维码
├─ 互动中心
│  ├─ 消息收件箱
│  ├─ 自动回复
│  ├─ 客服会话
│  ├─ 模板/订阅消息
│  └─ 群发任务
├─ 菜单与授权
│  ├─ 自定义菜单
│  ├─ 网页授权配置
│  └─ 授权记录
├─ 数据分析
│  ├─ 用户分析
│  ├─ 内容分析
│  ├─ 消息分析
│  └─ 渠道分析
└─ 系统
   ├─ 操作审计
   └─ SDK 能力矩阵
```

Swagger 和能力矩阵属于研发/运维入口，不放在运营人员的一级业务路径中。个人微信 Bot 继续作为独立模块入口。

## 6. 业务域与功能边界

| 业务域 | 业务页面要解决的问题 | 主要 SDK 类别 | 本地闭环 |
| --- | --- | --- | --- |
| 账号与接入 | 账号是否可用、接入地址是什么、凭据是否有效 | `Common`、Token 相关 | 账号档案、启停、连通性、凭据轮换、审计 |
| 用户运营 | 谁关注了、来自哪里、属于哪些标签、如何批量运营 | `User`、`UserTag`、`Groups`、`Scan` | 用户档案、同步任务、标签、分群、操作结果 |
| 内容运营 | 文章如何制作、复用、审核和发布 | `Media`、`Draft`、`FreePublish` | 素材、文章版本、草稿、审核、发布记录 |
| 菜单与授权 | 用户从哪里进入、菜单如何安全上线、授权如何追踪 | `Common`、`OAuth`、`QrCode`、`Url` | 菜单版本、预览、发布、回滚、授权应用和记录 |
| 互动中心 | 用户消息如何接收、分流、自动回复和转人工 | `AutoReply`、`Custom`、`CustomService`、`Template` | 消息、会话、规则、处理状态、人工接管 |
| 群发任务 | 面向分群的内容如何审批、发送和追踪 | `GroupMessage`、`Template` | 群发任务、目标快照、频控、结果和审计 |
| 数据分析 | 运营效果如何按账号、内容和渠道比较 | `Analysis`、`Scan`、`Comment` | 日快照、指标口径、趋势和导出 |
| 高风险/行业 | 卡券、商户、发票、WiFi 等是否具有明确业务前提 | 对应高风险类别 | 独立评审、独立权限、独立验收，不阻塞基础运营 |

## 7. 关键业务流程

### 7.1 账号开通

1. 管理员创建账号档案并输入 AppId 和凭据。
2. 服务端保护凭据后保存，页面只显示“已配置/未配置”。
3. 执行连通性检查，保存微信错误码、时间和结果摘要。
4. 只有连通性通过且账号启用，才允许执行发布、群发和同步任务。
5. 所有失败均显示下一步动作，例如检查 IP 白名单、刷新凭据或重新授权。

### 7.2 文章发布

1. 从素材库选择或上传素材。
2. 创建文章及版本，自动保存本地草稿。
3. 按账号规则校验标题、摘要、封面、正文和链接。
4. 提交审核，记录审核人和审核意见。
5. 推送到微信草稿箱，保存远程 media_id。
6. 发布前显示目标账号、文章版本和风险提示；发布后记录远程结果。
7. 失败可重试，已成功的请求使用幂等键避免重复发布。

### 7.3 用户标签运营

1. 用户列表支持账号、关注状态、标签、来源、地区、时间和关键字筛选。
2. 标签以本地实体为主，后台同步微信端标识和数量。
3. 批量加/移除标签先生成操作任务，显示目标数量和限流进度。
4. 每个任务有成功、失败、跳过明细，可下载或重试。

### 7.4 自动回复与客服

1. 规则按优先级匹配关键词、关注、取消关注、菜单事件和无匹配兜底。
2. 回复内容引用本地素材或模板，不在规则中直接写远程 JSON。
3. 规则发布前校验冲突并记录版本。
4. 消息处理链路保存原始类型、用户、规则、回复状态和错误摘要。
5. 人工接管后，自动回复必须遵守会话状态和超时策略。

## 8. 权限、审计和安全要求

建议权限点：

- `WeixinManager.OfficialAccount.View`
- `WeixinManager.OfficialAccount.AccountManage`
- `WeixinManager.OfficialAccount.ContentEdit`
- `WeixinManager.OfficialAccount.ContentPublish`
- `WeixinManager.OfficialAccount.UserManage`
- `WeixinManager.OfficialAccount.MessageManage`
- `WeixinManager.OfficialAccount.AnalyticsView`
- `WeixinManager.OfficialAccount.SettingsManage`
- `WeixinManager.OfficialAccount.AuditView`

要求：

- 页面、应用服务和任务执行器都校验账号范围，不能只依赖下拉框传入的 `accountId`；
- 敏感字段服务端加密存储，DTO 不返回密文和明文；更新时空值保留旧值；
- 审计至少记录账号、平台、操作者、业务对象、动作、结果、错误码、任务 ID 和脱敏摘要；
- 审计详情不得包含凭据、完整 OAuth Code、AccessToken、用户隐私原文或完整请求体；
- 远程写操作默认需要二次确认；群发、菜单发布、凭据变更和删除操作必须记录操作者；
- 用户数据按公众号隔离，后续接入租户时沿用宿主的租户上下文，不在页面自行推断租户。

## 9. 统一后台主题与页面规范

现有后台已通过 `AdminTheme.js` 和 `AdminTheme.css` 提供 `system/light/dark` 三种主题，并能同步到 iframe。公众号页面必须：

- 使用 `_Layout_Vue` 或宿主统一布局，不另建一套后台壳；
- 使用 `AdminTheme.css` 的 `--admin-*` 变量，不在页面样式中固定白色背景、黑色文字或暗色阴影；
- 统一使用卡片、筛选栏、分页表格、抽屉/对话框、状态标签和任务进度组件；
- 在移动宽度下保证筛选、表格和编辑器可用；
- 所有用户可见文本进入 WeixinManager 的七套资源文件，中文为源语言；
- 帮助图标直接指向对应的账号、内容、用户、菜单或互动文档，不再全部指向总览页。

当前 [\_WeixinManagerPageStyles.cshtml](../../src/Extensions/Senparc.Xncf.WeixinManager/Senparc.Xncf.WeixinManager/Areas/Admin/Pages/Shared/_WeixinManagerPageStyles.cshtml) 含有大量固定颜色，后续页面重构时应改为主题变量；这属于统一后台风格的基础工作，不应由每个业务页面重复修补。

## 10. 分阶段实施顺序

### Phase 0：基础收口

- 增强 `MpAccount` 的凭据保护和多账号模型；
- 统一公众号网关、错误映射、任务状态和审计；
- 建立权限点、账号范围校验和主题化页面基类；
- 保留现有 URL 兼容入口；
- 为旧账号提供迁移、回滚和失败诊断。

### Phase 1：账号、用户和标签运营

- 将现有账号页改为安全 DTO 和账号状态列表；
- 用户列表增加筛选、详情、标签管理、同步任务和批量任务；
- 修正同步的并发、取消、断点和失败重试；
- 逐步将现有 `UserApi`、`UserTagApi`、`GroupsApi` 调用下沉到应用服务。

### Phase 2：内容中心

- 素材库、文章编辑器、文章版本和本地草稿；
- 微信草稿箱同步、审核和发布记录；
- 图片/封面/图文素材校验、复用和失效处理；
- 将当前原始 HTML 和直接 `media_id` 输入替换为业务表单，保留高级诊断入口但不作为主流程。

### Phase 3：菜单、二维码和网页授权

- 菜单本地版本、预览、发布、回滚和条件菜单；
- 渠道二维码活动、场景值和扫码统计；
- OAuth 应用配置、授权记录和业务用户绑定；
- 现有 JSON 菜单页迁移为版本化树编辑器。

### Phase 4：互动中心和消息运营

- 接收消息、会话、自动回复规则、客服接管；
- 模板/订阅消息模板管理和发送任务；
- 群发任务的审批、频控、目标快照和结果明细；
- 连接现有 `XncfMpMessageHandler`，避免出现第二套消息分发机制。

### Phase 5：分析和高级能力

- 用户、内容、消息和渠道分析快照；
- 评论、卡券、商户、发票、物流、WiFi 等按业务前提单独立项；
- 支付、小程序、企业微信和开放平台进入各自的 bounded context 评审，不通过“公众号页面加按钮”扩展。

## 11. 首个开发切片与验收标准

确认本 SPEC 后，首个可交付切片建议为“安全公众号账号中心 + 统一网关基础”：

1. 多账号列表、创建、编辑、启停和删除保护；
2. 凭据加密迁移，读取 DTO 不再包含敏感值；
3. 账号详情显示接入地址、配置状态、Token 健康、最近连通性和最近审计；
4. 网关提供统一的账号选择、Token 获取、微信错误码映射和超时；
5. 所有账号写操作和连通性检查写入审计；
6. 亮色、暗色、跟随系统三种主题下页面无固定白底/黑字冲突；
7. 中文和至少一种非中文资源验证通过；
8. 旧的账号、用户、菜单、草稿 URL 仍可访问，并逐步迁移到新业务入口；
9. 单元测试覆盖凭据保留/替换、账号范围校验、错误码映射和审计写入；
10. 集成测试覆盖数据库迁移、账号保存、连通性失败和页面 AJAX 返回结构。

首个切片完成后，再按 Phase 1 至 Phase 5 的业务闭环推进，而不是按 SDK 类别数量推进。
