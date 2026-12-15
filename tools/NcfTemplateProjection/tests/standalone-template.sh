#!/usr/bin/env bash
set -euo pipefail

tool_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
tool_dll="$tool_root/bin/Debug/net10.0/NcfTemplateProjection.dll"
test_root="$(mktemp -d "${TMPDIR:-/tmp}/ncf-standalone-test.XXXXXX")"
trap 'find "$test_root" -depth -delete' EXIT
mkdir -p "$test_root/baseline/App" "$test_root/baseline/Service" "$test_root/baseline/Host" "$test_root/src/Local"
printf '%s\n' '{"currentVersion":"1.0.0"}' > "$test_root/version.json"
touch "$test_root/src/NcfPackageSources.sln"

cat > "$test_root/baseline/App/App.csproj" <<'EOF'
<Project><ItemGroup><ProjectReference Include="../Service/Service.csproj" /><ProjectReference Include="../../src/Library.csproj" /></ItemGroup></Project>
EOF
printf '%s\n' '<Project />' > "$test_root/baseline/Service/Service.csproj"
printf '%s\n' '<Project />' > "$test_root/baseline/Host/Host.csproj"
printf '%s\n' '<Project />' > "$test_root/src/Local/Local.csproj"
printf '%s\n' '<Project><PropertyGroup><AssemblyName>Sample.Library</AssemblyName><Version>1.2.3</Version></PropertyGroup></Project>' \
  > "$test_root/src/Library.csproj"
cat > "$test_root/baseline/Baseline.sln" <<'EOF'
Microsoft Visual Studio Solution File, Format Version 12.00
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "App", "App\App.csproj", "{11111111-1111-1111-1111-111111111111}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Service", "Service\Service.csproj", "{22222222-2222-2222-2222-222222222222}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "SourceOnly", "..\src\SourceOnly.csproj", "{33333333-3333-3333-3333-333333333333}"
EndProject
Global
    GlobalSection(ProjectConfigurationPlatforms) = postSolution
        {33333333-3333-3333-3333-333333333333}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
    EndGlobalSection
EndGlobal
EOF

{
  cat <<'EOF'
{
  "sourceRoot":"baseline",
  "targetRoot":"target/back-end",
  "targetRepositoryRoot":"target",
  "templateProjectPath":"Template.csproj",
  "sourceSolutionPath":"Baseline.sln",
  "solutionPath":"back-end/NCF.sln",
  "versionConfigPath":"version.json",
  "logDirectory":"logs",
  "stateDirectory":"state",
  "ownedPrefixes":[""],
  "preservedTargetPaths":["Tools/**"],
  "localProjects":[{"source":"src/Local","target":"Local","projectFile":"Local.csproj","solutionFolder":"XncfModules"}],
EOF
  sed -n '/  "ignoredRelativePaths": \[/,/^  ],/p' "$tool_root/template-projection.json"
  sed -n '/  "obsoleteTargetPaths": \[/,/^  ],/p' "$tool_root/template-projection.json"
  cat <<'EOF'
  "projects":[
    {"source":"App/App.csproj","target":"App/App.csproj","preserveProjectReferences":["../Service/*.csproj"]},
    {"source":"Service/Service.csproj","target":"Service/Service.csproj"},
    {"source":"Host/Host.csproj","target":"Host/Host.csproj"}
  ]
}
EOF
} > "$test_root/manifest.json"

run_projection() {
  dotnet "$tool_dll" "$@" --repository-root "$test_root" --manifest manifest.json
}

if output="$(run_projection generate 2>&1)"; then
  echo "Missing packaging project must fail before writing backend files." >&2
  exit 1
fi
[[ "$output" == *"Template packaging project is missing:"* ]]
[[ ! -f "$test_root/target/back-end/App/App.csproj" ]]

cat > "$test_root/target/Template.csproj" <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><PackageVersion>0.0.0</PackageVersion></PropertyGroup>
  <ItemGroup><Content Include="back-end/**/*" /></ItemGroup>
</Project>
EOF
for relative in \
  Senparc.Web/App_Data/AIWorkspaceVersions/snapshot/data.txt \
  Senparc.Web/App_Data/AIWorkspaces/workspace/data.txt \
  Senparc.Web/App_Data/DataProtection-Keys/key.xml \
  Senparc.Web/App_Data/install-finished.txt \
  Senparc.Web/App_Data/Database/local.db \
  Senparc.Web/App_Data/OpenAiImageTemp/image.png \
  Senparc.Web/wwwroot/NcfPackages/package.zip \
  Senparc.Web/cache.tmp \
  Senparc.Web/debug.log \
  cache.tmp \
  .idea/workspace.xml; do
  mkdir -p "$test_root/baseline/$(dirname "$relative")"
  printf '%s\n' runtime > "$test_root/baseline/$relative"
done
mkdir -p "$test_root/target/back-end/Tools/GenerateDbMigration" "$test_root/target/back-end/Tools/Keep"
printf '%s\n' '<Project><ItemGroup><ProjectReference Include="../../Senparc.ExtensionAreaTemplate/Senparc.ExtensionAreaTemplate.csproj" /></ItemGroup></Project>' \
  > "$test_root/target/back-end/Tools/GenerateDbMigration/GenerateDbMigration.csproj"
printf '%s\n' '<Project />' > "$test_root/target/back-end/Tools/Keep/Keep.csproj"
run_projection generate > /dev/null
run_projection check > /dev/null
[[ ! -f "$test_root/target/back-end/Tools/GenerateDbMigration/GenerateDbMigration.csproj" ]]
[[ -f "$test_root/target/back-end/Tools/Keep/Keep.csproj" ]]
[[ ! -d "$test_root/target/back-end/Senparc.Web" ]]
[[ ! -f "$test_root/target/back-end/cache.tmp" ]]
[[ ! -d "$test_root/target/back-end/.idea" ]]
! grep -q '33333333-3333-3333-3333-333333333333' "$test_root/target/back-end/NCF.sln"
dotnet sln "$test_root/target/back-end/NCF.sln" list | grep -q 'App/App.csproj'
dotnet sln "$test_root/target/back-end/NCF.sln" list | grep -q 'Host/Host.csproj'
dotnet sln "$test_root/target/back-end/NCF.sln" list | grep -q 'Local/Local.csproj'
grep -q '"XncfModules", "XncfModules"' "$test_root/target/back-end/NCF.sln"
grep -q 'PackageReference Include="Sample.Library" Version="1.2.3"' "$test_root/target/back-end/App/App.csproj"
cp "$test_root/target/back-end/NCF.sln" "$test_root/solution-before.sln"
run_projection generate > /dev/null
cmp "$test_root/solution-before.sln" "$test_root/target/back-end/NCF.sln"

# Runtime data created after projection must also be excluded from NuGet content.
mkdir -p "$test_root/target/back-end/Senparc.Web/App_Data/DataProtection-Keys"
printf '%s\n' runtime > "$test_root/target/back-end/Senparc.Web/App_Data/DataProtection-Keys/key.xml"
content="$(dotnet msbuild "$test_root/target/Template.csproj" -getItem:Content)"
[[ "$content" != *"key.xml"* ]]
[[ "$content" == *"App.csproj"* ]]
rm "$test_root/target/back-end/Senparc.Web/App_Data/DataProtection-Keys/key.xml"

printf '%s\n' '<Project><ItemGroup><ProjectReference Include="../../Missing/Missing.csproj" /></ItemGroup></Project>' \
  > "$test_root/target/back-end/Tools/Keep/Keep.csproj"
if output="$(run_projection check 2>&1)"; then
  echo "References in preserved, non-solution projects must be validated." >&2
  exit 1
fi
[[ "$output" == *"Tools/Keep/Keep.csproj: template project reference is missing"* ]]
printf '%s\n' '<Project />' > "$test_root/target/back-end/Tools/Keep/Keep.csproj"

printf '%s\n' '<Project><ItemGroup><ProjectReference Include="../../../baseline/Service/Service.csproj" /></ItemGroup></Project>' \
  > "$test_root/target/back-end/App/App.csproj"
if output="$(run_projection check 2>&1)"; then
  echo "Existing projects outside the backend must not hide source dependencies." >&2
  exit 1
fi
[[ "$output" == *"template project reference is missing or outside the backend"* ]]

printf '%s\n' '<Project><ItemGroup><ProjectReference Include="../Missing/Missing.csproj" /></ItemGroup></Project>' \
  > "$test_root/baseline/App/App.csproj"
if output="$(run_projection generate 2>&1)"; then
  echo "Unresolved source references must not be silently dropped." >&2
  exit 1
fi
[[ "$output" == *"project reference does not resolve:"* ]]
echo "Standalone template tests passed."
