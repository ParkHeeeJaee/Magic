#!/usr/bin/env bash
url="${1:-http://localhost:80/health}"
max="${2:-60}"
for i in $(seq 1 "$max"); do
  if curl -fsS "$url" >/dev/null 2>&1; then
    echo "OK: $url"
    exit 0
  fi
  sleep 1
done
echo "TIMEOUT: $url"
exit 1
