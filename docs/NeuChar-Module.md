# NeuChar Module

`AdminChat` has been extracted into `Senparc.Xncf.NeuChar`.

## Runtime Boundary

- NeuChar owns conversations, messages, Memory, Workspace tools, attachments,
  Harness trajectories, AppServices, SSE and the Razor page.
- Admin remains the host for authentication, user-directory enrichment, system
  log chat tools, WeixinClaw bindings and NeuCharPivot integration.
- NeuChar does not reference `Senparc.Areas.Admin`.

## Database

NeuChar owns the `NEUCHAR_` tables and has migrations for SQLite, SQL Server,
MySQL, PostgreSQL, Oracle and DM. On installation, the module checks for
`ADMIN_AdminChat*` tables and copies existing rows into the corresponding
NeuChar tables. The copy is idempotent and keeps identifiers so existing
WeixinClaw session bindings remain addressable.

## Package

Release packaging is enabled in the module project:

```bash
dotnet pack src/Extensions/Senparc.Xncf.NeuChar/Senparc.Xncf.NeuChar.csproj -c Release
```

The package embeds the NeuChar Razor assets and includes the module readme.
