# unity-headless-host/Dockerfile
FROM ubuntu:22.04

ENV DEBIAN_FRONTEND=noninteractive PYTHONUNBUFFERED=1
RUN apt-get update && apt-get install -y \ 
    libglib2.0-0 libglu1-mesa libxcursor1 libxrandr2 libxi6 libxinerama1 \
    libnss3 libasound2 ca-certificates curl bash tini \
    && rm -rf /var/lib/apt/lists/*

# 비루트 유저(보안/운영상 권장)
RUN useradd -m -u 10001 app
WORKDIR /app

# Jenkins/CI가 만든 빌드 산출물 복사
# (Build/LinuxServer/Server.x86_64 등 전체 복사)
COPY --chown=app:app ./Build/LinuxServer/ /app/

# 엔트리포인트/헬퍼 스크립트는 해당 파일이 존재하는 경로 기준으로 지정
COPY unity-headless-host/entrypoint.sh /entrypoint.sh
COPY util/wait-until.sh             /wait-until.sh

# CRLF 방지 + 실행 권한
RUN sed -i 's/\r$//' /entrypoint.sh /wait-until.sh \
 && chmod +x /entrypoint.sh /wait-until.sh

# 로그 디렉터리
RUN mkdir -p /logs && chown app:app /logs
VOLUME ["/logs"]

USER app

# 헬스체크: 준비 파일 존재 여부로 확인
HEALTHCHECK --interval=10s --timeout=3s --retries=10 \
  CMD test -f /logs/ready || exit 1

# Tini로 좀비 프로세스/시그널 처리
ENTRYPOINT ["/usr/bin/tini","--","/entrypoint.sh"]
