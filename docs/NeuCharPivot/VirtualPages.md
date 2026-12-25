# NeuCharPivot virtual pages

NeuCharPivot virtual pages let an XNCF module expose an editable, portable
administration page without compiling a new `.cshtml` file. A module keeps its
normal `IAreaRegister` menu and optionally adds `PivotPageRegistrations`; the
Admin shell appends those entries below the module menu and keeps nested
`ParentMenuId` relationships.

## Register a page

```csharp
using Senparc.Ncf.Shared.Abstractions.Pivot;

public IReadOnlyList<PivotPageRegistration> PivotPageRegistrations =>
    new[]
    {
        new PivotPageRegistration(
            pageKey: "overview",
            title: "Overview",
            icon: "fa fa-th-large",
            parentMenuId: "module-settings",
            sortOrder: 100,
            appendToAreaMenu: true)
    };
```

`pageKey` is module-local. NCF qualifies it as
`<moduleUid>:<pageKey>` before persistence and routing, so two modules cannot
silently address the same page. Set `appendToAreaMenu` to `false` when a page
should be available to a module-controlled link but not appear in the area
menu.

## Portable JSON format

The editor saves JSON revisions. JSON is used rather than YAML so the same
document can be validated by the server, transported through the existing
ChangeSet API, and rendered by the browser without an additional parser.
`tenantId`, `ownerId`, and `moduleUid` are server-bound metadata; exported
definitions must not be trusted to change them.

```json
{
  "schemaVersion": 1,
  "pageKey": "Senparc.Xncf.Example:overview",
  "title": "Overview",
  "parameters": ["objectId"],
  "nodes": [
    {
      "id": "layout",
      "type": "Grid",
      "children": [
        {
          "id": "notice",
          "type": "Alert",
          "properties": {
            "message": "The page is live",
            "type": "success"
          }
        },
        {
          "id": "load",
          "type": "Function",
          "moduleUid": "Senparc.Xncf.Example",
          "functionKey": "example.list",
          "requiredScope": ["Tenant"],
          "bindings": {
            "tenantId": { "source": "CurrentTenantId" }
          }
        },
        {
          "id": "records",
          "type": "Table",
          "properties": { "sourceNodeId": "load" },
          "columns": [
            { "key": "name", "label": "Name", "width": 220, "sortable": true }
          ]
        }
      ]
    }
  ]
}
```

Supported visual nodes are `Page`, `Stack`, `Grid`, `Card`, `Text`, `Table`,
`List`, `Input`, `Button`, and `Alert`. `Function` is a data/action node; it
does not grant access by being present in JSON. The server resolves the
registered Function, checks its Pivot scope and persisted policy, validates
the current tenant/user/object context, applies a timeout, and sanitizes its
output before the browser receives it.

## Editing and publication

Open a registered page and choose **编辑页面**. The editor provides:

- drag-and-drop component placement and ordering;
- property editing for common `Table`, `List`, `Input`, `Button`, and
  notification components;
- Function selection from the server catalog;
- a JSON import/export panel for migration between environments;
- live preview using the same component metadata that the runtime page uses.

Saving creates an immutable Draft revision and a `PivotPage` ChangeSet.
Submission and publication continue through the existing independent approval
workflow. A draft is never visible from the runtime page until its ChangeSet
has been promoted.

Module Functions should be exposed through the normal FunctionRender/
Abstractions contracts. Cross-module calls are represented by the target
module UID and Function key in the page definition; the same server-side
authorization path is used regardless of which module owns the Function.
