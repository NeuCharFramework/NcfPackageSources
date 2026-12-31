# NeuCharPivot virtual pages

NeuCharPivot virtual pages let **any XNCF module** expose an editable,
portable administration page without compiling a new `.cshtml` file. A module
may implement `IAreaRegister` for normal Razor pages, but virtual pages are
registered on the base `IXncfRegister` contract. This means modules without an
area can also provide pages and receive them below their module menu.

The implementation deliberately separates four concerns:

1. **Module registration** declares stable page identity and menu placement.
2. **Blueprint** describes the visual tree and data/action bindings.
3. **Visual editor** edits the same blueprint used by runtime rendering.
4. **Runtime gates** validate tenant, owner, Function capability and output.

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

`PivotPageRegistrations` is available directly on `XncfRegisterBase`, so an
ordinary module does not need to implement `IAreaRegister`. `pageKey` is
module-local. NCF qualifies it as
`<moduleUid>:<pageKey>` before persistence and routing, so two modules cannot
silently address the same page. Set `appendToAreaMenu` to `false` when a page
should be available to a module-controlled link but not appear in the area
menu.

Modules may provide registrations as optional seed pages, but administrators
do not need to modify module source code for every custom page. The global
**Admin → NeuCharPivot → Virtual Pages** catalog provides **Create module
page**. It accepts an already loaded XNCF module, a local page key, title, and
icon, then creates the first owner-scoped Draft and ChangeSet. The page opens
in the same visual editor and subsequently appears in that module's
**Settings/Execute → Virtual Pages** tab. This is the normal path for
operator-created pages; `PivotPageRegistrations` remains useful for module
authors who want to ship a standard page seed with their package.

## AI-friendly blueprint format

The canonical interchange format is JSON, validated by
[VirtualPages.schema.json](./VirtualPages.schema.json). JSON was chosen as the
runtime format because it is directly supported by the browser, ASP.NET, the
ChangeSet API, and structured AI output without adding a second parser. An AI
agent can generate the blueprint using the schema, then the visual editor can
show and refine it. A future YAML adapter can compile YAML into this same JSON
contract; YAML must not create a second runtime dialect.

Recommended AI generation rules:

- always emit `schemaVersion: 1`;
- always emit the registered qualified `pageKey`;
- use stable, descriptive node IDs and never use array indexes as IDs;
- use `Function` only for a registered Function key;
- connect `Table`/`List` through `properties.sourceNodeId`;
- connect `Button` through `properties.functionNodeId`;
- declare every `PageParameter` in the root `parameters` array;
- never invent tenant, owner, permission, or Function capability values;
- use the optional root `access` object to restrict page visibility with
  `roleCodes`, `permissionCodes`, or `userIds`; any matching subject grants
  access, while empty lists allow every authenticated administrator;
- keep text in `Text`/`Alert` properties, never raw HTML or scripts;
- return only the blueprint JSON, without Markdown fences, when calling an
  automated import endpoint.

`tenantId` and `ownerId` are server-bound metadata. `moduleUid` is descriptive
in an export, while the server derives the authoritative module from the
route and registration. Client JSON cannot use these fields to cross module,
tenant, or owner boundaries.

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

The editor shows the revision, ChangeSet ID and review status. Submit a saved
draft, have a different administrator approve it in **ChangeSet review**, then
use **Refresh** in the editor and publish the approved version. Refresh is
disabled while you have unsaved edits. If another tab has saved a newer draft,
copy your JSON before reloading and compare the two versions. Saving a new
revision requires a new approval. The Function picker uses the same allowed
catalog as draft validation; runtime access is checked again on every call.

Module Functions should be exposed through the normal FunctionRender/
Abstractions contracts. Cross-module calls are represented by the target
module UID and Function key in the page definition; the same server-side
authorization path is used regardless of which module owns the Function.

## Administrator acceptance script

1. Sign in as an administrator with permission to create and approve ChangeSets.
2. Open the global NeuCharPivot page catalog and choose **Create page**.
3. Select the target XNCF module, enter a title and local page key, then create
   the page. The qualified key should be `<moduleUid>:<pageKey>`.
4. In the visual editor, drag a `Grid`, `Text`, `Function`, `Table`, `Input`,
   and `Button` onto the canvas. Put the `Table` inside the `Grid`, bind it to
   the `Function`, and set the `Button` to call a Function node.
5. Use the page access section to leave the page open to all administrators,
   or enter role codes, permission codes, and/or administrator IDs. Access
   lists use OR semantics; the server remains authoritative.
6. Save the draft. Confirm that the returned revision is non-zero, then submit
   it for approval. Use a different administrator for an R2 or higher change.
7. Approve it from the ChangeSet review page. The submitting administrator
   should receive both a NeuBell item and a durable personal inbox message.
8. Click the NeuBell item or open the personal inbox and choose **Go to
   handling**. The page editor should open with the correct module and page key.
9. Publish the approved revision. Return to the owning XNCF module and open
   the page from its virtual-page menu entry.
10. Verify that the page renders in the selected theme, the table receives
    real Function output, inputs are accepted, and the button executes only
    when both page access and Function policy allow it.

## Operator access script

1. Sign in as an operator account with a role or permission included in the
   page access policy.
2. Open the owning XNCF module and select the virtual page from its menu.
3. Confirm that the page definition loads and that the operator can use its
   inputs and permitted buttons.
4. Sign in as a second operator that does not match the policy. The page
   route and the published page API must both refuse access; posting a Function
   request directly must also be denied.
5. Add a new role or permission to the policy, publish a new revision, and
   repeat step 1 to confirm access changes only after publication.

NeuBell is the real-time, compact entry point for actionable unread items.
Personal inbox messages are the durable record and can be revisited, filtered,
marked read, or followed to the owning page. A module should publish durable
messages through `IUserMessagePublisher`; it should not depend directly on
the Admin UI or on NeuBell internals.
