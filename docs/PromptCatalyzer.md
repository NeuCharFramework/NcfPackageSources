# PromptCatalyzer

PromptCatalyzer is the PromptRange optimization workflow implemented by the
AgentsManager and PromptRange modules. This page is intentionally short and
tracks the current source layout. Historical repair reports are not maintained
in this repository.

## Current Components

- `Senparc.Xncf.PromptRange` owns the PromptRange editor, target shooting, and
  optional AI grading flow.
- `Senparc.Xncf.AgentsManager` owns the PromptCatalyzer Agent, optimization
  ChatGroup, optimization service, and remote controllers.
- `PromptOptimizationPlugin` exposes the function-calling operations used by
  the PromptCatalyzer Agent.
- `PromptOptimizationChatTaskHandler` runs the optimization ChatGroup and
  publishes the result through the NCF EventBus.
- `PromptOptimizationKernelFallbackService` is used when the Agent path does
  not produce a usable result.

## Initialization API

The controller is protected by the administrator authorization policy:

```text
GET  /api/Senparc.Xncf.AgentsManager/PromptCatalyzerInitAppService/CheckStatus
GET  /api/Senparc.Xncf.AgentsManager/PromptCatalyzerInitAppService/GetAvailableModels
POST /api/Senparc.Xncf.AgentsManager/PromptCatalyzerInitAppService/Initialize
```

Initialization requires an enabled Chat-capable AI model. The service ensures
both persisted records exist:

- AgentTemplate name: `PromptCatalyzer`
- ChatGroup name: `PromptCatalyzer-OptimizationGroup`

Existing records are repaired when the Agent is missing its
`PromptOptimizationPlugin` function binding. Initialization must be performed
through the protected API or the PromptRange UI; do not create these records
with ad hoc SQL.

## Optimization API

```text
POST /api/Senparc.Xncf.AgentsManager/PromptOptimizationAppService/OptimizeAsync
```

The request contains `PromptCode`, `PromptContent`, an optional
`UserRequirement`, and the current model parameter context. The controller
ensures initialization before publishing the optimization request.

The Agent path must:

1. Read the current prompt with `GetPromptInfo`.
2. Analyze historical model scores with `AnalyzeModelScores`.
3. Call `CreateOptimizedPrompt` exactly once for the final version.
4. Leave target shooting and AI grading to the PromptRange page.

The service uses a per-prompt single-flight guard. A successful optimization
creates a new PromptRange version; it does not overwrite the existing prompt.

## Source Of Truth

When this page disagrees with the source, tests, or current API behavior, treat
the source and tests as authoritative and update this page in the same change.
