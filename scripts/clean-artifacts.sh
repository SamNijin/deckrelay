#!/usr/bin/env bash
# Deletes GitHub Actions artifacts older than the given number of hours.
# Usage: clean-artifacts.sh OWNER/REPO HOURS    (DRY_RUN=1 only lists them)
set -euo pipefail
repo=$1
hours=$2
[[ "$hours" =~ ^[0-9]+$ ]] || { echo "HOURS must be a whole number." >&2; exit 2; }
cutoff=$(date -u -d "-$hours hours" +%Y-%m-%dT%H:%M:%SZ)

list=$(gh api --paginate "repos/$repo/actions/artifacts?per_page=100" \
  --jq '.artifacts[] | select(.expired | not) | [.id, .created_at, .size_in_bytes, .name] | @tsv')

count=0
bytes=0
while IFS=$'\t' read -r id created size name; do
  [[ -n "$id" && ! "$created" > "$cutoff" ]] || continue
  if [[ -z "${DRY_RUN:-}" ]]; then
    gh api --silent --method DELETE "repos/$repo/actions/artifacts/$id"
  fi
  echo "$created  $((size / 1048576)) MB  $name"
  count=$((count + 1))
  bytes=$((bytes + size))
done <<< "$list"
verb=Deleted
[[ -z "${DRY_RUN:-}" ]] || verb="Would delete"
echo "$verb $count artifacts, $((bytes / 1048576)) MB."
