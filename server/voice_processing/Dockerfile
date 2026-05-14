FROM python:3.11-slim

# 운영 편의
ENV PYTHONUNBUFFERED=1 PIP_DISABLE_PIP_VERSION_CHECK=1 PYTHONPATH=/app

WORKDIR /app

## (불필요) 별도 네이티브 빌드 필요 없음 → 슬림 이미지 그대로 사용

# 1) 의존성 설치(캐시 활용)
COPY server/voice_processing/requirements.txt /app/requirements.txt
RUN pip install --no-cache-dir -r requirements.txt

# 2) 앱 코드 복사(모델 파일 포함)
COPY server/voice_processing/ /app/

# 3) 비루트 실행
RUN useradd -m appuser && chown -R appuser:appuser /app
USER appuser

# 4) 서비스 포트
EXPOSE 9000

# 5) 헬스체크
HEALTHCHECK --interval=20s --timeout=3s --retries=10 \
  CMD python -c "import urllib.request; urllib.request.urlopen('http://127.0.0.1:9000/health', timeout=2)" || exit 1

# 6) 실행 디렉터리: server.py가 /app 에 있음
WORKDIR /app

# 7) FastAPI 실행(server:app)
CMD ["uvicorn","server:app","--host","0.0.0.0","--port","9000","--workers","2"]
