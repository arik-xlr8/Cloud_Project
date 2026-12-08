#!/usr/bin/env bash
set -euo pipefail
# Linux x64 only. Pinned release and SHA256 from the upstream release checksums.
mkdir -p .tools/gitleaks
curl --fail --silent --show-error --location \
  https://github.com/gitleaks/gitleaks/releases/download/v8.30.1/gitleaks_8.30.1_linux_x64.tar.gz \
  --output .tools/gitleaks.tar.gz
echo '551f6fc83ea457d62a0d98237cbad105af8d557003051f41f3e7ca7b3f2470eb  .tools/gitleaks.tar.gz' | sha256sum --check --strict
tar -xzf .tools/gitleaks.tar.gz -C .tools/gitleaks gitleaks
