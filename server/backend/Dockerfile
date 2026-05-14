# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .

# ★ 정확한 csproj 경로를 명시 (자동 탐색 지양)
ARG PROJECT=server/backend/backend
RUN set -eux; \
    CSPROJ="$(find "$PROJECT" -maxdepth 1 -type f -name '*.csproj' | head -n1)"; \
    echo ">> Using project: ${CSPROJ}"; \
    dotnet restore "$CSPROJ"; \
    # 퍼블리시 출력은 /publish 로 '고정'
    dotnet publish "$CSPROJ" -c Release -o /publish --no-restore; \
    echo '== publish listing =='; ls -al /publish; \
    # 핵심 산출물 검증
    test -f /publish/backend.dll || (echo '❌ /publish/backend.dll missing' && exit 1); \
    \
    # ---- NetKiwi 네이티브 자동 배치 (레포에 파일이 있는 경우) ----
    # repo 경로: server/backend/backend/netkiwi/runtimes/linux-x86-x64/lib/libkiwi.so*
    mkdir -p /publish/netkiwi/runtimes/linux-x86-x64/lib; \
    cp -a server/backend/backend/netkiwi/runtimes/linux-x86-x64/lib/libkiwi.so* \
          /publish/netkiwi/runtimes/linux-x86-x64/lib/ || true; \
    # 링크/권한 보정(복사 과정에서 링크가 깨지는 경우 방지)
    dir=/publish/netkiwi/runtimes/linux-x86-x64/lib; \
    if [ -d "$dir" ]; then \
      cd "$dir"; \
      # 깨진 작은 파일(링크 텍스트) 제거
      [ -f libkiwi.so ] && [ "$(stat -c%s libkiwi.so)" -lt 64 ] && rm -f libkiwi.so || true; \
      [ -f libkiwi.so.0 ] && [ "$(stat -c%s libkiwi.so.0)" -lt 64 ] && rm -f libkiwi.so.0 || true; \
      # 표준 링크 재생성
      [ -e libkiwi.so.0 ] || ln -s libkiwi.so.0.19.0 libkiwi.so.0; \
      [ -e libkiwi.so   ] || ln -s libkiwi.so.0       libkiwi.so; \
      chmod 755 libkiwi.so.0.19.0; \
      ls -l; \
      # 최종 존재 검증(레포에 없으면 이 검사는 통과하지 않아도 됨)
      [ -f libkiwi.so ] || echo '⚠️ libkiwi.so not present in repo; ensure NuGet/contentFiles or other method.'; \
    fi
    
# (build stage) /publish 에 모델 복사 + 검증
RUN set -eux; \
  mkdir -p /publish/netkiwi/models; \
  SRC_REPO="server/backend/backend/netkiwi/models"; \
  echo "== repo models exists? =="; \
  ls -al "$SRC_REPO" || true; \
  if [ -d "$SRC_REPO" ] && [ "$(ls -A "$SRC_REPO" 2>/dev/null | wc -l)" -gt 0 ]; then \
    echo ">> Copying models from repo: $SRC_REPO"; \
    cp -a "$SRC_REPO"/. /publish/netkiwi/models/; \
  else \
    echo "❌ models not found in repo (check .dockerignore or path)"; \
    exit 1; \
  fi; \
  echo '== models listing in /publish =='; ls -al /publish/netkiwi/models; \
  test -f /publish/netkiwi/models/extract.mdl || (echo '❌ /publish/netkiwi/models/extract.mdl missing' && exit 1)

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# 런타임 네이티브 의존성 + libdl 링크
RUN set -eux; \
    apt-get update; \
    apt-get install -y --no-install-recommends \
      ca-certificates curl \
      libstdc++6 libgcc-s1 \
      libgomp1 libopenblas0 libsndfile1 libatomic1; \
    if [ -e /lib/x86_64-linux-gnu/libdl.so.2 ]; then \
      ln -sf /lib/x86_64-linux-gnu/libdl.so.2 /usr/lib/x86_64-linux-gnu/libdl.so; \
    elif [ -e /lib/aarch64-linux-gnu/libdl.so.2 ]; then \
      ln -sf /lib/aarch64-linux-gnu/libdl.so.2 /usr/lib/aarch64-linux-gnu/libdl.so; \
    else \
      echo "libdl.so.2 not found for known arch"; exit 1; \
    fi; \
    rm -rf /var/lib/apt/lists/*

# 퍼블리시 산출물 복사
COPY --from=build /publish/ /app/

# 복사 결과 및 필수 파일 검증
RUN set -eux; ls -al /app; test -f /app/backend.dll

# (안전장치) 만약 퍼블리시가 /app/runtimes로 떨어진 경우를 대비
RUN set -eux; \
    [ -d /app/netkiwi/runtimes ] || { \
      [ -d /app/runtimes ] && { mkdir -p /app/netkiwi; ln -s /app/runtimes /app/netkiwi/runtimes; }; \
      true; \
    }

# 키위 so 탐색 경로
ENV LD_LIBRARY_PATH=/app/netkiwi/runtimes/linux-x86-x64/lib:$LD_LIBRARY_PATH

# 빌드 타임에 네이티브 의존성 누락 여부를 미리 검사(있으면 빌드 실패)
RUN set -eux; \
    if [ -f /app/netkiwi/runtimes/linux-x86-x64/lib/libkiwi.so ]; then \
      command -v ldd >/dev/null || (apt-get update && apt-get install -y --no-install-recommends ldd); \
      echo '== ldd check for libkiwi.so (or target) =='; \
      target=/app/netkiwi/runtimes/linux-x86-x64/lib/libkiwi.so.0.19.0; \
      [ -f "$target" ] || target=/app/netkiwi/runtimes/linux-x86-x64/lib/libkiwi.so; \
      ldd "$target" | tee /tmp/ldd.txt; \
      ! grep -q "not found" /tmp/ldd.txt || (echo "❌ Missing native deps. See above ldd output." && exit 1); \
    else \
      echo "⚠️ /app/netkiwi/.../libkiwi.so not present at build time (OK if provided via NuGet/contentFiles)."; \
    fi

ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000
ENTRYPOINT ["dotnet","/app/backend.dll"]

HEALTHCHECK --interval=20s --timeout=3s --retries=10 \
  CMD curl -fsS http://127.0.0.1:5000/health || exit 1