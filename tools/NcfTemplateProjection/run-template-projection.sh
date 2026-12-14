#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
tool_project="$repo_root/tools/NcfTemplateProjection/NcfTemplateProjection.csproj"

command="${1:-plan}"
shift || true

dotnet run --project "$tool_project" -- "$command" \
  --repository-root "$repo_root" \
  "$@"
