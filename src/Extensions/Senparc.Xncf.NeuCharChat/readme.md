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

The module can be packed with:

```bash
dotnet pack Senparc.Xncf.NeuCharChat.csproj -c Release
```
