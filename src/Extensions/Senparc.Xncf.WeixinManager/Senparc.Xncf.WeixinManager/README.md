# Senparc.Xncf.WeixinManager

`Senparc.Xncf.WeixinManager` is an NCF administration module for managing WeChat public-account configuration, users, tags, message handlers, and reusable notification templates.

## Features

- Persists `MpAccount`, `WeixinUser`, and `UserTag` data with DTOs and service layers.
- Supports account discovery, user synchronization, tag management, and WeChat-facing message handling.
- Provides local official-account article versions, a WYSIWYG editor with paste-image handling,
  server-side WeChat article-image uploads, local menu versions, and safe credential status views.
- Provides an official-account Operations center for auto-reply rules, message inbox records,
  template-message tasks, tag-based group-message tasks, analytics snapshots, QR campaigns,
  and a persisted media-library view.
- Provides `WeixinService`, `XncfMpMessageHandler`, and template base types for module integrations.
- Uses Senparc.Weixin APIs and NCF's multi-database context conventions.

## Platform coverage (1.1.2-preview.14)

Open `/Admin/WeixinManager/Capabilities` to browse the local SDK class inventory.
Select a platform name to open its workspace or a status count to clear other filters
and inspect that platform/status from page one. Filtering does not call WeChat.

| Platform | Partial / catalogued classes | Available workflows | Examples not covered |
| --- | ---: | --- | --- |
| Official Account | 30 / 39 | Articles, menus, audiences, QR codes, templates, OAuth, semantic queries, cards, invoices, merchant lookups | Remaining high-risk write APIs |
| Mini Program | 10 / 44 | Diagnostics, links, subscriptions, analytics, logistics queries, and explicitly confirmed delivery-order creation/cancellation; delegated review and release via Open Platform | Other not-yet-covered Mini Program APIs and delivery operations |
| WeChat Pay | 2 / 5 | Merchant diagnostics, orders, refunds, bills, APIv3 base payments, gated red-packet queries | Fund sending |
| WeCom | 10 / 59 | Directory, external contact lookup, customer tags, messaging, media, customer service, meetings and rooms | Remaining OA-style write APIs |
| Open Platform | 10 / 32 | Component authorization, code templates, domain and ICP lookup, delegated Mini Program lifecycle, CloudBase and Cloud Run queries | Cloud resource mutation |

The baseline is an SDK XML snapshot supplemented by the referenced `SemanticApi` and
`BasePayApis` classes. Method totals are not delivered-operation counts or account
permissions. Delegated APIs count under the SDK that exposes them. No class is marked
fully implemented; zero confirmed SDK gaps does not imply complete module coverage.

Two account-scoped queries are available on demand to module administrators:

- **Operations → Templates** calls `TemplateApi.GetPrivateTemplateAsync` for the enabled
  official account. Filter by title or ID and choose a template to fill the ID.
  Content, examples and provider errors are not returned. No message is sent by the lookup.
- **WeCom → Inventory → Members** lists visible departments through `MailListApi.GetDepartmentListAsync`.
  Select a department or enter its ID, then explicitly request members. Child departments
  are excluded by default. Directory access depends on the account's WeCom permissions.

The queries record audit actions `template.list` and `work.recipients.departments`.
Neither runs on page load. Both extend existing partially covered SDK classes; they
do not increase the catalog denominator (177 snapshot classes plus two supplements).

Mini Program logistics order creation and cancellation are separate, explicitly selected
write operations. Both require the operator to type the exact merchant order ID again before submission.
Creation validates sender/recipient details and cargo fields on the server; cancellation
also requires the order, provider and OpenID references. Both validate account-bound IDs
on the server and record only the action/outcome in the audit trail
(not names, phone numbers or addresses).
The UI blocks duplicate clicks and the service does not retry provider requests; creation
masks the returned waybill number. The merchant order ID is sent unchanged for
provider-side correlation; after an ambiguous network failure, check the provider before
manually submitting again.

Review IDs are sent to the browser as strings, including IDs above JavaScript's
safe integer range. Gray and full releases require the same approved review on a
fresh server check. If the account or gray percentage changes during confirmation,
verify the target and confirm again.

## Personal Weixin Bot

The module also supports the personal Weixin Bot channel used by Tencent's
[official openclaw-weixin package](https://www.npmjs.com/package/@tencent-weixin/openclaw-weixin). It implements
the iLink HTTP JSON protocol directly and does not require the OpenClaw runtime.

- Open `/Admin/WeixinManager/WeixinClaw` to scan a QR code and connect an account.
- Polls inbound text messages with a persisted `get_updates_buf` cursor.
- Stores `message_id + seq` receipts for idempotent processing.
- Protects bot tokens with ASP.NET Data Protection.
- Exposes `IWeixinClawMessageHandler` for Admin Chat, NeuBell, or custom routing.
- Exposes `IWeixinClawMessageSender` / `WeixinClawMessageService.SendTextAsync()` for outbound text.
- Supports outbound images, files, and voice files through `getuploadurl`, the iLink CDN upload
  flow, and `sendmessage`.
- Downloads inbound image, voice, video, and file media from the iLink CDN, decrypts it, and stores it
  under the host `App_Data/WeixinClawMedia` directory for authenticated conversation display.
- Requests a tenant-scoped private-attachment import through the FileManager Abstractions EventBus
  contract. The message record keeps the resulting FileManager file ID; if FileManager is unavailable,
  the original Weixin conversation copy remains usable and the import error is recorded separately.
- Persists the latest inbound user and protected `context_token`, so the Admin page can send a reply after
  the phone sends at least one message. The page reports an actionable error instead of treating a
  context-less send as delivered.
- Persists inbound and outbound text records in `WeixinManager_WeixinClawMessageRecord`; the Admin page
  provides a polling conversation window and shows `sending`, `sent`, and `failed` states. The window
  also supports image, file, and voice-file uploads.

Sends require the inbound `context_token` for the same recipient, preserved without trimming.
Completing a poll updates the cursor/running status without clearing the stored inbound sender or context.
Replying to a stored inbound record uses that record's sender and context; an invalid reply record is
rejected rather than silently sending to a different conversation. Media sends without a reply record
only reuse the latest context when its sender matches the recipient.

An HTTP success with `ret=0` means the API accepted the request, not that the phone displayed it.
The official response's `message_id` is optional: its absence does not make an accepted request fail.
The official `ret` field is also optional; as in Tencent's sender, a supplied nonzero `ret` is a business
failure, while an omitted `ret` is preserved as absent rather than fabricated as zero.
The existing `sent` state means API submission, not a read/delivery receipt. Business errors still
produce a `failed` record. Native voice sends support SILK and MP3 encoding declarations only; other
audio formats must be sent as files. Outbound audio is not transcoded, and the module does not invent sample rate,
bit depth, or duration metadata.

### Conversation media playback

- Incoming `video_item` (item type 5) is downloaded/decrypted and stored as MP4 rather than ignored.
  Video and audio responses support HTTP Range requests for browser seeking.
- SILK voice recordings, including old `.bin` files, are detected from their actual header. The
  authenticated playback endpoint decodes them to 24-kHz, mono, signed 16-bit PCM WAV on demand.
  A `.playback.wav` sidecar is cached; the original recording and its download URL are preserved.
- Decoding reuses the existing `DrAbc.SilkSharp` 2.0.8 dependency. It deliberately uses the
  [file-based codec API](https://github.com/DrAbcOfficial/SilkSharp/blob/d67621ce42e833469875706518878afe2a3c730d/SilkSharp/Codec/SilkDecoder.cs):
  the package's POSIX buffer API incorrectly reads an output-only `open_memstream`, causing empty
  or corrupt output. Calls are serialized, input framing is validated, and temporary snapshots/PCM
  files are removed after conversion. No recording is uploaded to a decoding service.
- The legacy native decoder requires at least three packets (normally 60 ms). Short/truncated input,
  packets exceeding its 5-KB bound, and input/estimated or actual PCM above 50 MB are explicitly
  rejected before playback instead of invoking unsafe native paths or exhausting memory.
- Deploy the package's native runtime assets alongside the application. Supported bundled targets
  include Windows x86/x64, Linux x86/x64/ARM/ARM64, and macOS ARM64; unsupported targets produce an
  explicit playback error. The existing codec dependency is GPL-3.0-or-later.
- Browser-compatible MP4 video is played directly, not transcoded. H.264/AAC has been verified;
  other codecs still require browser support. The original download remains available if playback fails.
- Videos discarded by older versions cannot be reconstructed from an already-advanced poll cursor;
  resend them after deploying this update.

The page refreshes connection state immediately when opened and continues periodic refreshes. Initial
server-rendered account data uses camelCase, matching the AJAX response. Only the conversation composer
remains; the duplicate bottom send form and its visibility/manual-context state have been removed.

Playback tests cover generated SILK, malformed framing, cancellation, cached conversion, video decryption,
and Range-enabled media results. Set `WEIXINCLAW_VOICE_SAMPLE` to the provided 4.2-second local fixture
when running its opt-in regression test; private recordings are not committed as test assets.

### Protocol verification (2026-10-03)

The [Weixin Open Documentation ClawBot page](https://developers.weixin.qq.com/doc/aispeech/knowledge/openapi/Clawbotrelated.html)
documents the `/api/v1/wechat/*` login/channel wrapper, not the full direct iLink `sendmessage` contract.
The direct protocol was cross-checked against Tencent's published
[`@tencent-weixin/openclaw-weixin` 2.4.9 source](https://registry.npmjs.org/@tencent-weixin/openclaw-weixin/-/openclaw-weixin-2.4.9.tgz),
particularly `src/api/types.ts`, `src/api/api.ts`, `src/messaging/send.ts`, and `src/cdn/upload.ts`.

- JSON property names are case-sensitive on output: `type`, `text_item.text`, `image_item.media`,
  `voice_item.media`, and `file_item.media` / `file_item.len` must not use C# property casing.
- Text, image, voice, and file messages all use `message_type: 2` (BOT) and `message_state: 2`
  (FINISH). The content type is `item_list[].type`: text=1, image=2, voice=3, file=4.
- Outbound `msg` includes `from_user_id: ""`, the recipient, `client_id`, message type/state, items,
  and context; `run_id` is optional. Server-only inbound fields and null payload branches are omitted.
- JSON POSTs use `AuthorizationType: ilink_bot_token`, `Authorization: Bearer <bot_token>`,
  a random uint32 decimal string encoded as base64 in `X-WECHAT-UIN`, and `Content-Type: application/json`.
  App headers are `iLink-App-Id: bot` and `iLink-App-ClientVersion: 132105`; `base_info.channel_version`
  is `2.4.9`, with NCF identified by `bot_agent`. QR creation is a token-less POST; status polling is GET.
- Upload requests use `rawsize` / `rawfilemd5` for plaintext, `filesize` for PKCS7-padded
  AES-128-ECB ciphertext, and a lowercase hex `aeskey`. Following the official sender, the
  outgoing media `aes_key` is base64 of that hex string; file `len` is plaintext size as a string.
- Contract tests compare complete parsed JSON objects (including field names and value types),
  authenticated request headers, business-error handling, optional response fields, and uint64 IDs.
  Pipeline tests exercise the actual send services, decrypt their uploaded ciphertext to verify
  plaintext/MD5/sizes/key encoding, and confirm that polling preserves a usable reply context.

After the first successful inbound message, the account and Admin binding persist the latest
recipient and protected conversation context. This lets Admin Chat and NeuBell continue sending
after a page reload or process restart when the WeChat-side context is still valid. The Admin
integration also performs one startup NeuBell reconciliation and stores per-provider snapshot
fingerprints to avoid duplicate recovery messages. Apply the Admin module's latest database
migration before enabling this behavior in production, and persist ASP.NET Data Protection keys
across deployments; otherwise encrypted bot/context tokens cannot be recovered.

If the WeChat-side context has expired or the Data Protection keys were replaced, send a fresh
message from the phone to establish a new context. Verify that the actual phone displays the text
and media; unit tests and `ret=0` alone cannot prove delivery.

Concrete Admin Chat, NeuBell, Workflow, and Harness routing is implemented by the upper-layer Admin
integration rather than this channel module.

### Hosted-service tuning

The background WeixinClaw poller can be tuned with the `SenparcXncfWeixinManager:WeixinClaw:HostedService`
configuration section:

- `ScanIntervalSeconds` - account discovery interval, clamped to 1-300 seconds.
- `ErrorRetryDelaySeconds` - delay after `getupdates` returns a business error, clamped to 1-300 seconds.
- `ShutdownWaitSeconds` - host shutdown grace period for in-flight poll tasks, clamped to 1-60 seconds.
- `NotifyStopTimeoutSeconds` - timeout for the best-effort `notifystop` call, clamped to 1-30 seconds.

## Installation

```xml
<PackageReference Include="Senparc.Xncf.WeixinManager" Version="0.24.14" />
```

## Key API

- `MpAccountService` manages account configuration and `MpAccount` records.
- `WeixinService` provides module-level WeChat operations.
- `WeixinUser`/`WeixinUserDto` and `UserTag`/`UserTag_WeixinUserDto` represent synchronized user and tag data.
- `MpMessageHandlerAttribute` and `XncfMpMessageHandler` connect incoming WeChat messages to NCF handlers.
- `WeixinTemplateBase` and the `WeixinTemplate_*` types support reusable template messages.
- `FindWeixinApiController` exposes API discovery/management endpoints.

Store AppSecret, access tokens, and encryption keys in secure configuration. Validate WeChat signatures, scope account access by tenant/administrator, and treat synchronized user data as personal information.
