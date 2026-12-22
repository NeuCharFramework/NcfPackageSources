# Senparc.Xncf.NeuCharChat

NeuCharChat is the independent NCF administration conversation module formerly
implemented inside `Senparc.Areas.Admin`.

## Scope

- owner-scoped conversations, messages, attachments and Workspace access;
- Memory, PromptRange references and AI model usage;
- Simple, Plan and Execute Harness modes with trajectory persistence;
- module and Workflow tool composition;
- Razor UI, dynamic AppService APIs and SSE streaming;
- independent `NEUCHARCHAT_` database tables and migrations for SQLite, SQL Server,
  MySQL, PostgreSQL, Oracle and DM.

Admin integration is optional. The host may provide `INeuCharChatUserDirectory`
to enrich super-administrator statistics with display names. Existing
`ADMIN_AdminChat*` rows are copied into NeuCharChat tables during installation
when those legacy tables are present.

Streaming answers paint an animated text sheen on individual Markdown elements
so that long, scrolling answers remain readable. When the system requests reduced
motion or text clipping is unsupported, the preview uses ordinary visible text.

Harness approvals, resumes and branches use the currently selected chat model.
An AIKernel model can be used without configuring a default AI platform in
appsettings.json; selecting the default model still requires that configuration.

The Chat output setting allows 256–1,000,000 tokens per model response; the
default remains 2,000. For a selected AIKernel model, its existing `MaxToken`
setting caps the request when positive; zero means no additional model-specific
cap. The default appsettings model has no AIKernel cap. Models and providers may
enforce lower limits or count reasoning tokens as output. A provider rejection
that explicitly identifies a lower output limit is retried once at the model
request boundary, before any response update, and logged. Other errors and
partial responses are not retried by this mechanism.

The conversation footer reports provider-reported input, output, and total tokens
accumulated across all tracked turns in the current conversation, including
multi-call Harness runs. It is not limited to the most recent model response;
providers that do not return usage data remain unavailable in the total.

For Harness compaction, configure the model's context window in its AIKernel
capability profile. If unspecified, the window is estimated from the selected
output limit and logged when the estimate exceeds 32,768; this estimate does not
change the provider's actual context limit.

Workspace tool results share a 64,000-character per-turn budget, separate from
output tokens. Text and document reads return at most 4,000 characters per call.
Use document indexes and searches to locate relevant sections, follow
`nextOffset` for paged reads, check ETags, and report unread sections and the
continuation point if the budget is exhausted. This budget does not enlarge the
model's context window; large files can still require multiple turns.

The Chat Workspace asset panel provides read-only previews for text, Markdown,
HTML, images, PDF, DOCX/XLSX/PPTX, and RTF files. RTF is parsed locally and
rendered as escaped HTML; embedded objects, macros, fields, external resources,
and active content are not executed. The same panel uses the existing local
Three.js runtime for isolated GLB, GLTF, OBJ, STL, and ASCII/binary PLY model
previews, with bounded model/dependency sizes and triangle counts. The scene
explicitly uses Y-up by default; files authored with Z-up or X-up coordinates
can be switched in the viewer. Axes, grid, mesh visibility, wireframe,
smooth-shading, auto-rotate, and camera reset are available as local viewer
options.

Closing a chat observer does not cancel its active server-side run. After a
connection interruption, the browser checks and reattaches to the same run
without resending the request or replaying tools. Harness events are persisted
and can be inspected through the trajectory view. If the run outcome cannot be
confirmed, check the conversation and trajectory before retrying: tools may
already have executed. Active runs and recent completion status are held in
server memory, so a server restart does not resume a run from a checkpoint.

The module can be packed with:

```bash
dotnet pack Senparc.Xncf.NeuCharChat.csproj -c Release
```
