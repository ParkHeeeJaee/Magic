#!/usr/bin/env bash
set -euo pipefail

# 환경변수 (docker-compose에서 주입)
: "${PHOTON_APP_ID:=}"         # 필수
: "${PHOTON_REGION:=asia}"     # 예: asia, jp, us
: "${ROOM_PREFIX:=duel-}"
: "${FUSION_TICK_RATE:=60}"    # Unity에서 Application.targetFrameRate로 적용
: "${LOG_PATH:=/logs/server.log}"

# 종속 서비스가 있다면 여기에 대기(옵션)
# /wait-until.sh http://api:8080/health 30 || true

# 이전 run 표식 제거
rm -f /logs/ready || true

# 유니티가 환경변수 읽을 수 있도록 그대로 전달 (C#에서 Environment.GetEnvironmentVariable로 읽음)
echo "[entrypoint] Starting Unity headless..."
set -x
# -batchmode/-nographics는 대부분 Server 빌드에선 불필요하지만 안전하게 포함 가능
./Server.x86_64 -batchmode -nographics -logfile "$LOG_PATH" 2>&1 & 
child=$!

# SIGTERM 핸들 → 자식 정상 종료 대기
term_handler() {
  echo "[entrypoint] Caught SIGTERM, stopping Unity (PID=$child)..."
  kill -SIGTERM "$child" 2>/dev/null || true
  wait "$child" || true
  echo "[entrypoint] Unity stopped."
  exit 0
}
trap term_handler SIGTERM

# 준비 파일 감시(유니티 쪽에서 생성하면 헬시 OK)
# 준비 파일은 Unity 쪽 C#에서 '/logs/ready'를 쓰도록 구현(아래 스크립트 참고)
touch /logs/booting

# 포그라운드 wait
wait "$child"
