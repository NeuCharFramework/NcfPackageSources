#!/usr/bin/env bash
set -euo pipefail

tool_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
tool_dll="$tool_root/bin/Debug/net10.0/NcfTemplateProjection.dll"
if [[ ! -f "$tool_dll" ]]; then
  echo "Build NcfTemplateProjection in Debug before running this test." >&2
  exit 1
fi

test_root="$(mktemp -d "${TMPDIR:-/tmp}/ncf-projection-test.XXXXXX")"
cleanup() {
  rm -f "$test_root"/logs/*.json "$test_root/state/last-projection.json" \
    "$test_root/target/App.csproj" "$test_root/baseline/App.csproj" \
    "$test_root/src/NcfPackageSources.sln" "$test_root/src/Current.csproj" \
    "$test_root/src/Legacy.csproj" "$test_root/src/Fallback.csproj" \
    "$test_root/manifest.json" "$test_root/version.json"
  rmdir "$test_root/logs" "$test_root/state" "$test_root/target" \
    "$test_root/baseline" "$test_root/src" "$test_root" 2>/dev/null || true
}
trap cleanup EXIT

mkdir -p "$test_root/src" "$test_root/baseline" "$test_root/target"
cat > "$test_root/src/NcfPackageSources.sln" <<'EOF'
Project("{GUID}") = "Current", "Current.csproj", "{GUID}"
EOF
cat > "$test_root/src/Current.csproj" <<'EOF'
<Project><PropertyGroup><AssemblyName>Senparc.Xncf.Sample</AssemblyName><Version>1.0.1-preview.2</Version></PropertyGroup></Project>
EOF
cat > "$test_root/src/Legacy.csproj" <<'EOF'
<Project><PropertyGroup><AssemblyName>Senparc.Xncf.Sample</AssemblyName><Version>1.0.0-preview.1</Version></PropertyGroup></Project>
EOF
cat > "$test_root/src/Fallback.csproj" <<'EOF'
<Project><PropertyGroup><PackageId>Senparc.Xncf.Fallback</PackageId><Version>2.0.0</Version></PropertyGroup></Project>
EOF
cat > "$test_root/baseline/App.csproj" <<'EOF'
<Project><ItemGroup><PackageReference Include="Senparc.Xncf.Sample" Version="0.1.0" /><PackageReference Include="Senparc.Xncf.Fallback" Version="0.1.0" /></ItemGroup></Project>
EOF
cat > "$test_root/manifest.json" <<'EOF'
{"sourceRoot":"baseline","targetRoot":"target","targetRepositoryRoot":"target","templateProjectPath":"","versionConfigPath":"version.json","logDirectory":"logs","stateDirectory":"state","projects":[{"source":"App.csproj","target":"App.csproj"}]}
EOF
printf '%s\n' '{"currentVersion":"1.0.0"}' > "$test_root/version.json"

dotnet "$tool_dll" generate --repository-root "$test_root" \
  --manifest manifest.json --package-version-mode source --no-prune > /dev/null
grep -q 'Include="Senparc.Xncf.Sample" Version="1.0.1-preview.2"' "$test_root/target/App.csproj"
grep -q 'Include="Senparc.Xncf.Fallback" Version="2.0.0"' "$test_root/target/App.csproj"

printf '%s\n' 'Project("{GUID}") = "Legacy", "Legacy.csproj", "{GUID}"' >> "$test_root/src/NcfPackageSources.sln"
if output="$(dotnet "$tool_dll" check --repository-root "$test_root" \
  --manifest manifest.json --package-version-mode source 2>&1)"; then
  echo "Expected an error for duplicate solution projects." >&2
  exit 1
fi
[[ "$output" == *"Multiple source projects match package Senparc.Xncf.Sample"* ]]
[[ "$output" == *"Current.csproj"* && "$output" == *"Legacy.csproj"* ]]

repo_root="$(cd "$tool_root/../.." && pwd)"
cat > "$test_root/manifest.json" <<EOF
{"sourceRoot":"$test_root/baseline","targetRoot":"$test_root/target","targetRepositoryRoot":"$test_root/target","templateProjectPath":"","versionConfigPath":"$test_root/version.json","logDirectory":"$test_root/logs","stateDirectory":"$test_root/state","projects":[{"source":"App.csproj","target":"App.csproj"}]}
EOF
cat > "$test_root/baseline/App.csproj" <<'EOF'
<Project><ItemGroup><PackageReference Include="Senparc.Xncf.DynamicData" Version="0.1.0" /></ItemGroup></Project>
EOF
dotnet "$tool_dll" generate --repository-root "$repo_root" \
  --manifest "$test_root/manifest.json" --package-version-mode source --no-prune > /dev/null
version="$(sed -n 's/.*<Version>\([^<]*\)<\/Version>.*/\1/p' \
  "$repo_root/src/Extensions/Senparc.Xncf.DynamicData/Senparc.Xncf.DynamicData.csproj" | head -1)"
[[ -n "$version" ]]
grep -q "Include=\"Senparc.Xncf.DynamicData\" Version=\"$version\"" "$test_root/target/App.csproj"
echo "Source package version tests passed."
