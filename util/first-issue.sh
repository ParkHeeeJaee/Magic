#!/bin/bash
set -e
# 1) 컨테이너 기동 (80포트 챌린지 응답 준비)
docker compose up -d nginx certbot

# 2) 최초 발급(도메인 소유 증명)
docker compose run --rm certbot certonly \
  --webroot -w /usr/share/nginx/html \
  -d "$(grep '^SERVER_NAME=' .env | cut -d= -f2)" \
  --email "$(grep '^EMAIL=' .env | cut -d= -f2)" \
  --agree-tos --no-eff-email

# 3) nginx 재시작 (443 ssl 설정 활성화)
docker compose restart nginx
echo "[OK] Certificate issued & nginx reloaded."
