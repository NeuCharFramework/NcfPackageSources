# Dev → NCF 身份、实例授权及算力接入：开发规范 Draft

状态：**待 dev 端实现、审查及联调**。本文提供给 dev 端开发人员或开发 AI；本文所有新路径和响应均为提议，不代表现网已有接口。未经双方确认、实现和安全测试，不得启用生产登录或发放生产凭据。

## 1. 目标与约束

1. 用户可在 NCF 安装中或已有管理员账号绑定过程中，登录或注册 `https://dev.senparc.com`，不必预先注册应用、填写 appId 或 Secret。跳过、取消和 dev 不可用不能妨碍本地安装或本地登录。
2. 一个 dev 身份只有在用户明确操作并成功绑定 NCF 管理员后，才能登录该管理员。身份登录、实例接入、NeuChar 和 AI 资源授权是不同操作。
3. 保留现有 NeuChar 等站点的授权协议和行为；不要修改或停止原有接口。新旧协议及凭据互不混用，不默认其账户 ID、AppKey 和 OAuth client ID 等价。
4. dev 是身份提供方和授权服务器；NCF 是用户部署的客户端。**不得在安装包、前端或公开仓库放置共享 client secret**。公开 `client_id` 仅用于标识客户端，不证明程序或实例可信。
5. OAuth 用于授权，身份采用 OpenID Connect（OIDC）或本规范定义的设备流身份扩展；不得直接把任意 access token 或用户输入的账号信息当作身份凭证。应优先采用成熟、受维护的 OAuth/OIDC 服务端和客户端库，不手写密码学或 JWT 校验。
6. 协议和数据模型必须考虑多租户、集群、并发、重启、重试、撤销、备份和密钥轮换。不得在日志、错误信息、遥测或审计中记录密码、授权码、token、device code 或密钥。

## 2. 场景与信任边界

| 场景 | 主流程 | 前提 |
| --- | --- | --- |
| 固定可信域名的 Web NCF | OIDC Authorization Code + PKCE S256 | 每个客户端的 HTTPS 回调地址已**精确登记**，不支持通配符、开放重定向或根据请求 Host 动态信任回调。 |
| 内网、localhost 或无法预登记回调的 NCF | OAuth 2.0 Device Authorization Grant + 下述身份扩展 | 服务端向 dev 发起授权、轮询；用户通过可信浏览器访问 dev 并核对短码。 |
| 安装后绑定 | 本地管理员已认证后发起上述流程 | NCF 在绑定提交时再次验证同一管理员、租户及操作会话；要求 CSRF 防护和近期本地重新认证。 |
| 绑定后 dev 登录 | 使用相同授权方式登录 | NCF 仅依据已保存的 `(issuer, subject, tenant)` 精确查找可登录的管理员，禁止自动创建或因邮箱、手机号、名称相同而合并账号。 |

Web 固定回调方案的登记和所有权核验由 dev 实现。未经核验不能向公共客户端添加任意回调；自行部署且无法安全注册回调的实例一律采用设备流。不能把 Web 服务的私有回调当成原生应用 loopback 的特例。NCF 不可根据未经可信代理校验的 Host/Forwarded 头生成授权回调。已登记站点也不能仅凭一个回调域名被认为是未受攻击的官方 NCF。

安装前尚无管理员：NCF 必须先证明发起者有权初始化该实例，且把安装及授权操作与发起浏览器安全绑定。部署环境应限制安装入口，仅 HTTPS（本地开发另行受控），并在安装锁内重新检查安装状态。设备授权不能代替安装入口访问控制；安装失败、重复安装、会话失效或取消均不得形成管理员绑定。切勿将尚未认证的任意浏览器轮询结果绑定到另一位安装者。

dev 不应把客户端上报的实例名、域名或公开 client_id 当作身份认证。NCF 或用户浏览器被入侵后，本协议不能保证其不会被冒用。

## 3. 公共安全规则

- 仅使用 HTTPS、正常验证证书，严格验证 issuer；禁止关闭证书检查、密码模式、implicit grant 和任意 URL 重定向。
- 登录页明确显示 dev 域名；使用用户常用浏览器完成认证，支持注册后回到当前授权页面。密码、MFA 和 dev cookie 不经过 NCF。
- 请求凭密码学安全随机数生成、短期有效、一次性消费。保存状态必须与本次客户端操作和浏览器绑定，不能使用固定 `state`。令牌短期有效、按 `aud`、scope、客户端和实例进行限制。
- 若支持多个授权服务器，验证授权响应 issuer 以防 mix-up；不要信任用户输入的 discovery 或 JWKS 地址。证书校验、签名算法白名单和密钥轮换必须正常工作。
- 使用速率限制与滥用检测：设备/用户码申请、验证、轮询、登录、注册、供应和撤销分别限流；分布式环境使用共享存储。所有敏感响应 `Cache-Control: no-store`。
- Web 端开启 CSRF、防点击劫持和安全 cookie；授权页面及确认流程不得开放重定向。敏感操作应要求近期重新认证，并按风险支持 MFA。
- dev 及 NCF 不应因为失败、取消、网络错误、无资源或局部供应失败而返回成功。错误需可诊断但不得泄漏其他用户或凭据。

## 4. Web 登录：OIDC 授权码 + PKCE

dev 提供标准 OIDC Discovery、JWKS、authorization、token、userinfo；endpoint 以实际 Discovery 元数据为准。NCF 配置可信 issuer，使用标准 OIDC 库。

1. NCF 对每次请求生成独立随机 `state`、`nonce`、`code_verifier`，将其与发起浏览器、用途（登录或绑定）、管理员与租户绑定；请求 `scope=openid`、`response_type=code`、`code_challenge_method=S256`。
2. dev 严格检查 client ID 和精确注册的 redirect URI；拒绝未注册回调、错误或缺失 PKCE，不允许 PKCE 降级。授权码短期、一次性，与客户端、回调和 challenge 绑定。
3. dev 登录或注册完成后返回授权码；NCF 校验 state 和操作会话，在服务端以 verifier 换取 token，校验 ID Token 的签名、允许的算法、issuer、audience、有效时间、nonce 及适用时的 `azp`。使用 UserInfo 时，其 `sub` 必须与 ID Token 一致。
4. `sub` 必须为 issuer 内稳定、不可复用的标识；即使用户改名、邮箱变更也不变。绑定存储 `iss` 和 `sub`，不依赖显示名称。NCF 可以调用短期 UserInfo 获得必要展示字段。

## 5. 无回调场景：设备授权与身份扩展

使用 [RFC 8628](https://www.rfc-editor.org/rfc/rfc8628) 设备授权；**设备流不是 OIDC Core 的授权码流程**，本节为双方约定的身份扩展，不能只在设备请求中添加 `openid` 就假定任何 OAuth 实现都符合它。

dev 在 NCF 公共客户端明确启用设备授权。对 `openid` 请求，dev 必须采用有明确受众和会话绑定的身份返回机制，建议 token 响应签发 ID Token：`iss`、`sub`、`aud`、`exp`、`iat` 与 OIDC 语义一致，`aud` 为 NCF client ID，签名可由可信 JWKS 验证；NCF 检查签名、算法、issuer、audience 和有效时间。设备请求允许客户端提供高熵 `nonce`，dev 原样放入签名 ID Token，NCF 与本次服务端会话中的值比较；这是本契约的扩展，须经 dev 和 SDK 明确实现和测试。UserInfo 的 `sub` 必须与 ID Token 一致。

### 5.1 创建设备授权

`POST /oauth2/device_authorization`，`application/x-www-form-urlencoded`。生产路径以 discovery 为准。

| 字段 | 说明 |
| --- | --- |
| `client_id` | dev 预注册的 NCF 公共客户端 ID。 |
| `scope` | 仅登录时为 `openid`；资源授权按第 6 节单独请求。 |
| `nonce` | 每次请求全新随机值；用于上述 ID Token 会话绑定。 |
| `instance_id` | 实例持久随机 ID，仅供关联，不构成认证。 |
| `instance_name` | 可选的未经验证的展示文本，限制长度并转义。 |

响应：

```json
{
  "device_code": "opaque-secret",
  "user_code": "ABCD-EFGH",
  "verification_uri": "https://dev.senparc.com/device",
  "verification_uri_complete": "https://dev.senparc.com/device?user_code=ABCD-EFGH",
  "expires_in": 600,
  "interval": 5
}
```

`verification_uri_complete` 为可选。`device_code` 只保存在 NCF 服务端，绝不可传给浏览器或记录日志。`user_code` 需短期有效、限速、防猜测且单次使用；授权页即使通过完整 URL 到达，也必须显示短码并要求用户与 NCF 页面核对。页面清楚说明设备授权可能被用于钓鱼，提醒用户只批准自己刚发起的请求。对于资源和费用相关的授权另设明确同意及近期强认证；不得把短码一致或实例名当成对 NCF 软件真实性的证明。

### 5.2 轮询与结果

`POST /oauth2/token`，表单字段 `grant_type=urn:ietf:params:oauth:grant-type:device_code`、`client_id`、`device_code`。服务端按 `interval` 轮询，不得提前轮询；`authorization_pending` 继续、`slow_down` 增加间隔、`access_denied` 和 `expired_token` 终止。授权码一次性消费；兑换成功但响应丢失需重新发起授权。

成功响应示例（仅示意）：

```json
{
  "token_type": "Bearer",
  "access_token": "opaque-short-lived-token",
  "id_token": "signed-id-token",
  "expires_in": 600,
  "scope": "openid"
}
```

NCF 校验 ID Token 后仅在本次操作关联的浏览器完成登录或绑定。过期、取消、换账号、安装状态变化、绑定者或租户变化必须拒绝。默认不发 refresh token；确有长期访问需要时，必须单独批准权限、采用轮换或发送方约束、检测重放并提供撤销。

## 6. 实例与资源授权

资源供应不得随登录隐式发生。NCF 已登录管理员或经安全验证的安装操作者可以发起单独同意：显示用途、实例、NeuChar 与 AI 的具体权限、可能费用；dev 支持拒绝各项，不将拒绝显示为成功。新用户无 dev 账号时可先注册，再回到同一个短期授权操作。

建议权限分为 `ncf.instance`、`neuchar.provision`、`ai.models.read`、`ai.credential.provision`；dev 必须按资源类型和用户同意进行授权，scope 不得单独代替用户与实例所有权检查。每个实例生成并安全保管独立密钥对，dev 可要求 [DPoP](https://www.rfc-editor.org/rfc/rfc9449.html) 绑定访问 token 及验证 `htm`、`htu`、`iat`、`jti`、`ath` 等；按 RFC 防重放。**DPoP 不是客户端认证，不能证明软件可信或防止用户批准攻击者发起的设备授权。**设备请求到 token 兑换的公钥绑定如需采用自定义扩展，须在实现前明确参数、标准兼容性及测试，禁止声称它是 RFC 8628 原生要求。

### 6.1 供应

建议 `POST /api/ncf/v1/instances/provision`，`application/json`，以已授权的短期 access token 调用；服务端按 token 验证用户、权限、实例和资源。若启用 DPoP，还须校验 token 的密钥绑定。用户第一次确认后，dev 为该用户与实例建立唯一关联，重复使用时不允许另一用户或另一实例密钥悄悄接管。密钥丢失和实例克隆必须经过所有者的恢复/迁移流程。

```json
{
  "instance_id": "random-persistent-instance-id",
  "instance_name": "Example NCF",
  "request_neuchar": true,
  "request_ai": true
}
```

`Idempotency-Key` 是随机操作 ID；服务端将其绑定用户、实例和请求摘要，重复相同请求不得重复创建资源或扣费，同 key 不同请求返回 `409`。仅服务端响应可包含实例专属凭据，且为最小权限，不能下发用户密码、第三方主密钥或其他实例凭据。

```json
{
  "instance_id": "random-persistent-instance-id",
  "neuchar": {
    "status": "ready",
    "developer_id": 123,
    "app_key": "example-app-key",
    "app_secret": "example-app-secret",
    "credential_version": "1"
  },
  "ai": {
    "status": "ready",
    "credential_id": "example-ai-credential",
    "credential": "example-scoped-ai-token",
    "credential_version": "1",
    "models": [{
      "id": "example-model-id",
      "display_name": "Example model",
      "platform": "NeuCharAI",
      "model_id": "example-model",
      "endpoint": "https://example.invalid/",
      "deployment_name": "",
      "api_version": "",
      "max_token": 8192,
      "capabilities": ["chat"]
    }]
  }
}
```

上述地址、标识和密钥均为虚构示例；不可用于生产。`status` 为 `ready`、`not_authorized` 或 `unavailable`；非 `ready` 不得包含密钥。AI endpoint 必须经 NCF allowlist、HTTPS 和平台校验，且不得覆盖现有手工配置。模型字段和 NeuCharAI 的真实凭据用法需与现有 SDK/AIKernel 核实。**不要假定 dev 可返回现有 NeuChar 开发者主密钥，或现有 NeuChar passport 可限制到单个实例**；若做不到限定和撤销，应先在 NeuChar 端实现实例专属授权或受限代理，不能下发通用密钥替代。

如果响应丢失后 dev 无法安全重发密钥，返回 `credential_recovery_required`，经所有者确认走恢复或轮换，不能创建重复资源。密钥在 dev 端也应加密保存、严格限制读取、配置轮换及审计。

### 6.2 状态、轮换与撤销

- `GET /api/ncf/v1/instances/{instance_id}`：只返回当前授权用户可见的状态、权限、版本和模型信息，不返回密钥。
- `POST /api/ncf/v1/instances/{instance_id}/credentials/rotate`：用户重新认证并确认后，按凭据类型幂等轮换；定义交付确认及旧凭据失效的安全过渡，响应丢失不能意外锁死实例。
- `POST /api/ncf/v1/instances/{instance_id}/revoke`：幂等撤销此实例的授权和凭据，不影响其他实例。
- `POST /oauth2/revoke`：遵循 RFC 7009 撤销 token，不能删除本地管理员。

所有接口都需验证主体对实例的操作权，包括同时持有相同 scope 的不同用户。禁止任意 ID 越权。OAuth 端点遵守对应标准错误；资源接口返回不含敏感数据的 `error`、`error_description`，采用 `400`、`401`、`403`、`404`、`409`、`429` 或 `5xx`，`429` 提供 `Retry-After`。

## 7. 持久化与安全前置

- dev 保存应用注册、授权同意、设备授权状态、用户/实例绑定、权限、凭据版本、撤销状态及审计。短期状态须支持原子消费、集群共享和自动过期。审计记录操作者、实例、操作类型、结果、时间和安全关联 ID，不记录秘密。
- NCF 必须通过数据库唯一约束保存 `(issuer, subject, tenant)` 的映射，并在所有支持的数据库实现迁移；并发绑定冲突拒绝，解绑/更换需经过本地管理员和 dev 授权确认。
- NCF 实例私钥及凭据须加密持久化；多节点共享且安全备份数据保护密钥，并定义恢复、轮换。NCF `SystemConfigService` 的保存日志已移除整个配置的序列化，但现有 `NeuCharAppSecret` 仍为普通字段；必须设计兼容的凭据加密及访问路径，不能直接把新密钥写入现有字段。历史日志可能已包含密钥，应按部署安全流程检查并轮换受影响的凭据。
- NCF 服务端在写数据库或创建管理员前验证必须安装的 AI 模块及依赖；缺少程序集时明确报错，不能仅依赖前端默认选择。具体模块和顺序须由宿主依赖分析和安装测试确定。
- SDK 提供异步、可取消、可注入 HTTP 客户端的强类型调用；处理标准错误、超时、限流、取消、密钥保护和证书校验。SDK 和 NCF 使用已审查的 OIDC/密码学库。dev 尚未实现时，只允许测试模拟，不得宣称已支持生产绑定。

## 8. dev 必须提供的自动化测试

以下为**dev 开发验收要求**，不是本仓库已经运行的测试。应在 dev 项目中提供可执行单元测试，并对协议、存储和 HTTP 端点添加集成测试；使用模拟时钟和隔离数据库，不能依赖真实账户或生产服务。

### 协议和身份单元测试

1. 授权码流程：合法 PKCE S256 成功；错误 verifier、缺失 challenge、`plain`、不同 client、不同 redirect、过期和重复兑换均失败；redirect 精确匹配，拒绝子域/路径/查询/编码差异和开放重定向。
2. OIDC：正确 issuer、audience、signature、nonce、时间及 `sub` 成功；错误 issuer/aud、签名、过期、未知/被禁算法、nonce 不匹配、UserInfo 的 `sub` 不一致均失败。JWKS 合法轮换成功，未知 key 不得绕过验证。
3. 设备授权：批准、拒绝、取消、过期；`authorization_pending`、`slow_down`、轮询间隔；设备码重放、并发兑换、用户码猜测/限流均符合协议。不同 nonce、不同请求之间不能串用身份结果；相同短码的并发操作只能成功消费一次。
4. 防钓鱼：授权页显示短码和未经验证标识的警示；没有用户明确同意或需要强认证时不发放资源权限；通过完整 URL 进入也要求核对短码。测试不得声称可完全消除社会工程攻击。
5. 密钥和 token：非法 scope、audience、被撤销或过期 token 被拒绝；如支持 DPoP，错误密钥、URI、方法、`ath`、时间及重放均失败。只获登录权限不能调用供应接口。

### 资源、隔离和可靠性单元测试

6. 按用户、实例及租户检查所有权；用户 A 的 token 无法读取、轮换、撤销用户 B 或另一实例的资源，即使两者 scope 相同。
7. 幂等键：相同请求并发和响应丢失后重试只创建一次、只计费一次；不同请求复用 key 返回 `409`。每种部分失败、事务回滚、不可恢复密钥和重试都不得显示完整成功。
8. 未授权、无算力、模型列表为空、服务超时、非法 endpoint 和资源被撤销都产生可区分状态；对已有绑定或凭据不静默覆盖。轮换失败不丢失有效旧凭据；重试、恢复及撤销均幂等。
9. 检查服务日志、审计、异常、HTTP 错误、状态接口及遥测，不包含测试注入的密码、device code、token、AppSecret、AI 凭据或私钥。验证服务未绕过 TLS 验证。

### 跨服务集成与安全验收

10. 两个 NCF 实例、两个 dev 用户与多个租户并发：注册、登录、授权、绑定、登录已绑定管理员、解绑和重绑，均无跨用户/实例/租户混淆。用真实数据库约束验证绑定竞争。
11. 安装期间取消授权、浏览器会话替换、安装完成前并发安装、dev 不可用或重启后恢复：不能错误绑定或阻止正常本地登录。已安装系统的绑定和解绑均验证本地认证、近期重认证及 CSRF。
12. 以真实 HTTPS 和可信证书联调 Web 与设备流，验证全链路 OIDC claims、撤销、密钥轮换、过期、无算力和手工配置不覆盖。上线前对授权页、回调、设备流钓鱼和密钥存储进行独立安全审查。

## 9. 交付与兼容

dev 交付：接口文档及 discovery、迁移与配置、权限/错误说明、自动化测试运行结果、威胁建模和运维手册。对旧站点接口做回归测试，不能强制迁移老用户。NCF/SDK 使用 mock 验证错误分支，待 dev 部署测试环境和提供测试客户端后再完成真实联调；未通过安全验收前不启用生产授权。

参考：[OAuth 2.0 Security BCP RFC 9700](https://www.rfc-editor.org/rfc/rfc9700)、[OAuth 设备授权 RFC 8628](https://www.rfc-editor.org/rfc/rfc8628)、[OpenID Connect Core](https://openid.net/specs/openid-connect-core-1_0.html)、[OAuth DPoP RFC 9449](https://www.rfc-editor.org/rfc/rfc9449)。

## 10. NCF 工作区交接（2026-12-14）

### 已完成

- Baseline 首次安装由宿主指定必需模块：AIKernel、FileManager、PromptRange、Workspace、MCP、AgentsManager、NeuCharChat。安装服务在连接字符串变更和管理员创建之前验证模块存在，并自动加入用户省略的必需模块；界面默认选择并禁用这些选项。系统模块和其他宿主保留原来的安装策略。NeuCharWorkflow、KnowledgeBase、Connectors 等扩展仍可按需选择，不因为代码引用就认定是基础对话的必需模块。
- 必需模块及其顺序配置在 [`Program.cs`](../tools/NcfWebAdminBaseline/Senparc.Web/Program.cs)，通用选择校验在 [`InstallerModuleRequirements.cs`](../src/Extensions/System/Senparc.Xncf.Installer/Domain/Services/InstallerModuleRequirements.cs)；该规则只约束**首次安装**，不是安装后的卸载限制，也不会自动修改已有系统。
- NCF 端已加入显式 dev 身份绑定的持久化核心：`issuer + subject + tenant` 规范化、管理员归属校验、绑定/查找/撤销服务、管理员与身份的数据库唯一约束，以及六种数据库迁移。该核心不改变现有本地登录协议，也不接受邮箱、手机号、名称或未经验证的 token 作为身份。
- NCF 端单元测试已覆盖 HTTPS issuer 规范化、非法 issuer 拒绝及数据库唯一索引；dev 端 OIDC/device authorization、真实 HTTP 联调和管理员登录页面仍属于后续阶段。
- [`SystemConfigService.cs`](../src/Extensions/System/Senparc.Xncf.SystemManager/Domain/Services/SystemConfigService.cs) 的同步与异步保存日志不再序列化配置及凭据。既有数据库中的密钥并未因此加密，历史日志也不会自动清除。
- 必需模块合并、缺失及选项映射有单元测试；同步/异步配置日志有凭据脱敏测试；安装界面的选项映射和错误显示有 Node 测试。

### 未实现，不能宣称已完成

- **dev 登录及管理员绑定尚未完整实现**：NCF 当前仅完成可复用的身份绑定持久化核心；Web OIDC、设备授权、安装期身份关联、绑定/解绑页面、登录入口、会话绑定及真实 dev 联调仍未实现。当前 NCF 本地管理员登录不受影响。
- **dev、NeuChar 和 AI 自动供应尚未实现**：无生产 API、SDK 调用、实例凭据存储、加密迁移、轮换或撤销。上文接口是待双方实现并确认的草案，不是现有 dev 承诺；也尚未修改或克隆 NeuChar SDK、创建 SDK 分支或生成本地 NuGet。
- 安装前访问者权限验证和安装期绑定的安全机制需要单独完成。设备码和公开客户端 ID 不能解决未经授权的首次安装问题。
- 本次没有进行真实 dev 联调或完整的全新数据库安装测试。升级到新的工作环境后，需先确认宿主启动时这些必需程序集均已扫描到，再用隔离数据库测试全新安装、缺少模块、不传模块、重复请求和安装后启动。

### 在新环境继续

1. 在 dev 项目实现并审查第 3–8 节，保留旧站点协议。提供测试环境的可信 issuer、discovery、公共 client ID、支持的 grant 与 scope；不要在交接文档中放入密码或密钥。
2. 确认 NeuChar 和 AI 提供的实例专属凭据及其调用方式、权限、失效和恢复语义；若不能发放受限凭据，先实现受限代理或专属令牌，不能把开发者主密钥下发到每个实例。
3. 实现 SDK 后，使用模拟 HTTP 和时钟测试协议成功、失败、取消、重放及超时；随后实现 NCF 后端、迁移、安装和登录界面，确保第 8 节的隔离及安全测试通过。
4. 当前仓库的目标测试命令（新增 `DevIdentityBindingTests`；若仓库其他项目存在独立编译错误，应单独记录，不得将其误报为 SSO 测试通过）：

   ```bash
   dotnet test tools/NcfWebAdminBaseline/Tests/Senparc.Areas.Admin.Tests/Senparc.Areas.Admin.Tests.csproj --filter 'FullyQualifiedName~InstallerModuleRequirementsTests|FullyQualifiedName~SystemConfigLoggingTests' -p:UseCheckedInXncfBuilderGeneratedCode=true
   node tools/NcfWebAdminBaseline/Tests/Senparc.Areas.Admin.Tests/Client/InstallerModuleSelectionTests.js
   ```

5. 确认测试环境支持后，使用独立数据库和专用测试账号完成第 8 节跨服务联调及独立安全审查。若系统此前保存过 NeuChar 或支付密钥，检查并安全处置历史日志，必要时轮换。
