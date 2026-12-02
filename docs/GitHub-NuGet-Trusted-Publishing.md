# GitHub NuGet Trusted Publishing

This repository can build and publish `Senparc.Ncf.*` and `Senparc.Xncf.*`
packages through `.github/workflows/publish-nuget.yml`.

The workflow uses GitHub OIDC and the official `NuGet/login` action. It does
not require a long-lived NuGet API key in the repository.

## Workflow Behavior

The workflow:

1. Restores and builds `src/NcfPackageSources.sln` with .NET 10 in Release
   configuration.
2. Collects packages under `artifacts/packages`.
3. Verifies the required abstraction packages were generated.
4. Uploads the package directory as a GitHub Actions artifact.
5. Publishes only when explicitly enabled.

Publishing is enabled in either of these cases:

- A manual `workflow_dispatch` run has `publish=true`.
- A push to `master` has the repository variable
  `ENABLE_GITHUB_NUGET_PUBLISH=true`.

Pull requests and ordinary pushes build packages but do not publish them.
Publishing uses the protected GitHub environment `nuget-production` and a
non-cancellable concurrency group so two production publishes cannot overlap.

## Required Configuration

### GitHub

Create the `nuget-production` environment and configure:

- Required reviewers, if human approval is desired.
- Deployment branch restrictions for the intended release branch.
- The environment secret `NUGET_USER`, containing the nuget.org profile name,
  not an email address and not an API key.

The publish job requires `id-token: write` and receives the temporary NuGet
credential from `NuGet/login`.

### NuGet

Create a Trusted Publishing policy that matches the actual repository and
workflow:

| Field | Value |
| --- | --- |
| Repository owner | `NeuCharFramework` |
| Repository | `NcfPackageSources` |
| Workflow file | `publish-nuget.yml` |
| Environment | `nuget-production` |

Limit policy scopes to the package IDs that this repository is allowed to
publish, normally `Senparc.Ncf.*` and `Senparc.Xncf.*`.

## Safe Verification Order

1. Run the workflow without publishing and inspect the build artifact.
2. Verify that the required packages and versions are correct.
3. Perform one controlled manual publish with `publish=true`.
4. Confirm the package owner, version, and contents on nuget.org.
5. Only after a successful controlled publish, set
   `ENABLE_GITHUB_NUGET_PUBLISH=true`.

Do not enable GitHub and Azure DevOps automatic publishing at the same time.
Keep `azure-pipelines.yml` until the new path has completed a real release and
the rollback path has been tested.

## Security Rules

- Never commit a NuGet API key, OIDC token, or deployment token.
- Do not print the temporary `NUGET_API_KEY` in logs.
- Keep publishing behind the protected environment and required reviewers.
- Keep package scopes narrow.
- Do not treat a successful package build as proof that a package was
  published or consumed successfully.

## Rollback

If automatic publishing fails:

1. Set `ENABLE_GITHUB_NUGET_PUBLISH` to `false` or remove it.
2. Re-enable the controlled Azure DevOps path if it is still available.
3. Fix the OIDC policy, environment, package scope, or version.
4. Publish a new package version after verification.

NuGet package versions cannot be overwritten.
