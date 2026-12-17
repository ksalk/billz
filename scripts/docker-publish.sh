#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
env_file="$root/.env"

# Read a single key from .env without sourcing it: values may contain shell
# metacharacters such as the semicolons in BILLZ_ALLOWED_HOSTS.
read_env() {
  local key="$1" line=""

  if [[ ! -f "$env_file" ]]; then
    return 0
  fi

  line="$(grep -E "^[[:space:]]*${key}=" "$env_file" | tail -n 1 || true)"
  if [[ -z "$line" ]]; then
    return 0
  fi

  line="${line#*=}"
  line="${line%\"}"
  line="${line#\"}"
  line="${line%\'}"
  line="${line#\'}"
  printf '%s' "$line"
}

tag="${1:-}"
if [[ -z "$tag" ]]; then
  echo "Usage: mise run docker-publish <tag>" >&2
  exit 1
fi
if [[ "$tag" == "latest" ]]; then
  echo "Refusing to publish with the mutable tag 'latest'. Use an immutable version tag." >&2
  exit 1
fi
if [[ ! "$tag" =~ ^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$ ]]; then
  echo "Invalid image tag: $tag" >&2
  exit 1
fi

registry="${BILLZ_REGISTRY:-$(read_env BILLZ_REGISTRY)}"
if [[ -z "$registry" ]]; then
  echo "BILLZ_REGISTRY is not set. Add it to .env or the environment." >&2
  exit 1
fi
if [[ "$registry" == *"://"* ]]; then
  echo "BILLZ_REGISTRY must be host[:port] without a scheme: $registry" >&2
  exit 1
fi
if [[ "$registry" == */ ]]; then
  echo "BILLZ_REGISTRY must not have a trailing slash: $registry" >&2
  exit 1
fi

platforms="${BILLZ_PLATFORMS:-$(read_env BILLZ_PLATFORMS)}"
platforms="${platforms:-linux/amd64}"

image="$registry/billz:$tag"
echo "Publishing $image for platforms $platforms"
exec docker buildx build --platform "$platforms" --tag "$image" --push "$root"
