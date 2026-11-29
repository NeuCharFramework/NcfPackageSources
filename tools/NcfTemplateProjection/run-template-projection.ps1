param(
    [ValidateSet("plan", "check", "generate")]
    [string]$Command = "plan",
    [string[]]$AdditionalArguments = @()
)

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "../..")
$toolProject = Join-Path $repoRoot "tools/NcfTemplateProjection/NcfTemplateProjection.csproj"

dotnet run --project $toolProject -- $Command `
    --repository-root $repoRoot `
    @AdditionalArguments
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
