## 1. 사용 도구

---

- 이슈 관리: Jira
- 형상 관리: GitLab
- 커뮤니케이션: MatterMost, Notion
- 디자인: Blender, Figma
- CI/CD: Jenkins, Docker

## 2. 개발 도구

---

### Game (Unity)

- **엔진**: Unity 6 (URP, DX11)
- **언어**: C#
- **네트워킹**: Photon Fusion 2
- **기능 구현**
    - 1 vs 1 PvP 결투 시스템
    - GameManager (Runner.Spawn 기반 플레이어 생성)
    - SpawnPoints.cs (A/B 단상 스폰 위치)
    - DuelManager (주문 시전/공격/카메라 제어)
    - SimpleKCC (이동/점프/중력 적용)
    - Vivox 음성 채팅 (PTT 기반)
- **빌드 타겟**
    - Windows 클라이언트 (.exe)

### Backend (ASP.NET Core)

- **프레임워크**: ASP.NET Core 8.0
- **패키지/기능**
    - Entity Framework Core (MySQL 연동)
    - JWT 인증 (Access/Refresh Token)
    - Redis 기반 세션/토큰 캐싱
    - Ranking API (솔로/팀)
    - Voice API (WebSocket 핸들러 → FastAPI 연동)
    - HealthCheck (`/health`)
- **구현한 주요 로직**
    - 매치/전투 기록 저장
    - Refresh Token 로직
    - MySQL Migration (EF Core)
    - Native 라이브러리 연동 (libdl.so, NetKiwi 형태)

---

### 🔊 Voice Processing (FastAPI + PyTorch)

- **프레임워크**: FastAPI (Python 3.11)
- **모델**: MultiTask KoELECTRA (주문 속성/행동/유효성 분류)
- **패키지**
    - torch==2.1.x
    - transformers==4.44.x
    - numpy, pydantic
- **구현 기능**
    - `/predict` 엔드포인트 (JSON: {text} → {attr, action, valid, result})
    - 모델 로딩 경로 (`MODEL_PATH`, `META_PATH`) 환경 변수화
    - Dockerfile: python:3.11-slim + torch/transformers 설치

---

### Frontend (Next.js)

- **프레임워크**: Next.js 14 → 정적 배포 (Nginx)
- **라이브러리**
    - axios (API 요청)
    - Tailwind CSS (스타일링)
    - next/image, next/link
- **기능**
    - Landing 페이지 (게임 다운로드 버튼, 소개)
    - Unity .exe 파일 다운로드 제공
    - Nginx SSL Termination 뒤에서 서비스
- **빌드/배포**
    - node:20-bookworm builder → nginx:alpine runner (멀티스테이지 Dockerfile)

---

### 🗄️ Database

- **DB**: MySQL 8
- **주요 테이블**
    - `users` (유저 정보)
    - `matches` (전투 로그)
    - `ranking` (랭킹)
    - `spells` (주문 기록)

---

### Infra / DevOps

- **도구**
    - Jenkins (CI/CD)
    - Docker / Docker Compose
    - Nginx (Reverse Proxy, SSL)
    - Certbot (HTTPS 인증서 자동화)
- **AWS EC2**: Ubuntu 22.04 LTS
- **포트 매핑**
    - Nginx: 80/443
    - Backend(API): 5266
    - Voice(FastAPI): 9000
    - MySQL: 3306
    - Redis: 6379
    - Jenkins: 18080
- **Jenkins Pipeline**
    - .NET Backend 빌드 & 배포
    - FastAPI Docker 빌드 & 배포
    - Nginx 리로드
    - Health Check 자동화

## 3. 개발 환경

---

### Language

- C# (Unity 6)
- .NET 8 (ASP.NET Core)
- Python 3.11 (FastAPI 마이크로서비스)
- TypeScript (Next.js 랜딩)

### Engine / Framework

- Unity 6 (URP, DX11)
- Photon Fusion 2 (네트워킹)
- Vivox (음성 채팅, PTT)
- ASP.NET Core 8 (Web API)
- FastAPI (음성 주문 분석 API)
- Next.js 14 (다운로드/랜딩 사이트)

### AI / NLP

- PyTorch
- Hugging Face Transformers
- 커스텀 MultiTask KoELECTRA 분류 모델
    
    (주문 텍스트 → attr/action/valid/result 추정)
    

### DB / Cache

- MySQL 8 (유저, 매치 기록, 랭킹)
- Redis 7 (세션/토큰, 캐시)

### Dev / Infra

- Docker, Docker Compose v2
- Nginx (Reverse Proxy, SSL Termination) + Certbot
- Jenkins LTS (CI/CD)
- AWS EC2 (Ubuntu 22.04 LTS)
- GitLab (소스/PR, 웹훅 → Jenkins)

### Build / Tooling

- Unity Windows Standalone 빌드(.exe)
- .NET 8 SDK / EF Core Migrations
- Node.js 20 (Next.js 빌드)
- Postman/Insomnia (API 테스트)
- Curl, jq 등 기본 CLI 도구

### IDE / Editors

- Visual Studio 2022 (Unity/.NET)
- Visual Studio Code (Infra/TS)
- PyCharm (FastAPI/모델 스크립트)

### OS / Runtime

- Windows 10/11 (Unity 빌드 머신)
- Linux x86_64 (서버 컨테이너 런타임)
- Ubuntu 22.04 LTS (EC2 호스트)

### Collaboration / Docs

- Jira (이슈 관리)
- Mattermost, Notion (커뮤니케이션/문서)
- Figma (간단한 페이지/배너 리소스)

## 4. 환경 변수

---

### Backend

```java
# ASP.NET Core
ASPNETCORE_URLS=http://+:5266
ASPNETCORE_ENVIRONMENT=Production

# DB (EF Core)
ConnectionStrings__Default=Server=mysql_db;Port=3306;Database=project;User=app;Password=****;SslMode=None;AllowPublicKeyRetrieval=true;

# JWT
Jwt__Issuer=magic-game
Jwt__Audience=magic-game-clients
Jwt__Key=****  # 32자 이상

# Redis
Redis__Host=redis_cache
Redis__Port=6379
Redis__Db=1

```

### Frontend

```java
VITE_API_URL=${API_URL}/api
```

## 5. CI/CD

---

### AWS

- 포트 번호
    
    
    | **Service** | **Port Number** |
    | --- | --- |
    | Nginx | 80/443 |
    | Backend (.NET API) | 5266 |
    | Voice Processing (FastAPI) | 9000 |
    | MySQL | 3306 |
    | Redis | 6379 |
    | Jenkins | 18080 |
    | Nginx Proxy Manager | 60081 |

### Docker

```bash
# 기존 도커 제거
sudo apt-get remove -y docker docker-engine docker.io containerd runc

sudo apt-get update

# 의존성 패키지
sudo apt-get install -y apt-transport-https ca-certificates curl gnupg-agent software-properties-common

# Docker 패키지 인증 키
curl -fsSL https://download.docker.com/linux/ubuntu/gpg | sudo apt-key add -

# 인증키 확인(선택)
sudo apt-key fingerprint 0EBFCD88

# Docker 저장소 추가
sudo add-apt-repository \
  "deb [arch=amd64] https://download.docker.com/linux/ubuntu $(lsb_release -cs) stable"

# 업데이트 후 설치
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io

# (권장) 현재 유저를 docker 그룹에 추가
sudo usermod -aG docker $USER
# 재로그인 또는: newgrp docker

```

### MySQL

```bash
# 1) MySQL 도커 이미지
sudo docker pull mysql:8.0

# 2) 3306 포트(테스트용; 운영은 내부통신 권장)
sudo ufw allow 3306

# 3) 컨테이너 실행 (테스트용 단독 기동)
sudo docker run -d --name mysql-server \
  -e MYSQL_ROOT_PASSWORD=<패스워드> \
  -p 3306:3306 \
  mysql:8.0

# 4) 상태 확인
sudo docker ps

# 5) 컨테이너 접속
sudo docker exec -it mysql-server bash

# 6) MySQL 접속
mysql -u root -p

```

```bash
-- 데이터베이스/사용자 생성 예시 (필요 시)
CREATE DATABASE magic CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

CREATE USER 'app'@'%' IDENTIFIED BY '비밀번호';
GRANT ALL PRIVILEGES ON magic.* TO 'app'@'%';
FLUSH PRIVILEGES;

```

### Jenkins

```bash
# 1) 최신 LTS 이미지
sudo docker pull jenkins/jenkins:lts

# 2) 18080 포트 허용(운영은 IP 제한)
sudo ufw allow 18080

# 3) Jenkins 컨테이너 실행 (Docker sock 마운트로 빌드/배포 자동화)
sudo docker run --name jenkins -d \
  -p 18080:8080 -p 50000:50000 \
  -v /home/jenkins:/var/jenkins_home \
  -v /var/run/docker.sock:/var/run/docker.sock \
  -e TZ=Asia/Seoul -u root \
  jenkins/jenkins:lts

# 4) 초기 관리자 비밀번호 확인
sudo docker logs jenkins | grep -A 2 "Please use the following password"

```

### Nginx

```java
# 1. 최신 LTS 버전의 Jenkins 이미지 다운로드
$ sudo docker pull jenkins/jenkins:lts

# 2. 18080 포트 개방
$ sudo ufw allow 18080

# 3. Jenkins 컨테이너 실행 (포트 18080으로 변경)
$ sudo docker run --name jenkins -d -p 18080:8080 -p 50000:50000 \
    -v /home/jenkins:/var/jenkins_home \
    -v /var/run/docker.sock:/var/run/docker.sock \
    -e TZ=Asia/Seoul -u root jenkins/jenkins:lts

# 4. Jenkins 초기 관리자 비밀번호 확인
$ sudo docker logs jenkins
```

- default

```bash
server {
    listen 80;
    listen [::]:80;
    server_name <your-domain>;

    # HTTP → HTTPS 리다이렉트 (인증서 발급 후 활성화)
    return 301 https://$host$request_uri;
}

server {
    listen 443 ssl http2;
    listen [::]:443 ssl http2;
    server_name <your-domain>;

    # Certbot 경로 (예시)
    ssl_certificate     /etc/letsencrypt/live/<your-domain>/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/<your-domain>/privkey.pem;

    # 정적 리소스(랜딩/다운로드)
    root /usr/share/nginx/html;
    index index.html;

    # Unity 클라이언트(.exe) 다운로드 경로 노출(예)
    location /downloads/ {
        alias /var/www/downloads/;   # 실제 파일 배치 경로
        autoindex on;
    }

    # Backend API 프록시 (ASP.NET Core 5266)
    location /api/ {
        proxy_pass http://backend:5266/;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    }

    # Voice Processing (FastAPI 9000) - 필요 시
    location /voice/ {
        proxy_pass http://voice_processing:9000/;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
    }

    # Jenkins (접근 제어 필요 시 allow/deny 사용)
    location /jenkins/ {
        proxy_pass http://jenkins:8080/jenkins/;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-Prefix /jenkins;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}

```

## 6. 배포 단계

### Backend

- Http server
    - Dockerfile
        
        ```java
        FROM python:3.11
        
        WORKDIR /app
        
        # ffmegp 설치 && libgl1 설치
        RUN apt-get update && apt-get install -y \
            ffmpeg \
            libgl1-mesa-glx \
            libgl1-mesa-dev \
            libglib2.0-0 \
            libsm6 \
            libxext6 \
            libxrender1
        
        COPY . .
        
        RUN pip3 install -r requirements.txt
        
        # 정적파일 생성
        RUN python manage.py collectstatic --noinput
        
        RUN python manage.py makemigrations
        RUN python manage.py migrate
        
        # 테스트 및 커버리지 리포트 생성
        RUN coverage run manage.py test --noinput
        RUN coverage xml -i
        
            
        CMD ["sh", "-c", "python3 manage.py migrate && \
            (celery -A proctormatic worker -l debug -P eventlet -c 8 &) && \
            (python3 manage.py start_scheduler &) && \
            python3 manage.py runserver 0.0.0.0:8000"]
        
        ```
        
    - Docker Container 적재
        
        ```java
        docker run -d -p 8000:8000 --name backend backend
        ```
        

### Frontend

- Http server
    - Dockerfile
        
        ```java
        # 빌드 단계
        FROM node:18 AS build
        
        WORKDIR /app
        
        # 의존성 설치
        COPY package*.json ./
        RUN npm install
        
        # 소스 코드 복사 및 빌드
        COPY . .
        RUN npm run build
        
        # Nginx 설정 단계
        FROM nginx:alpine
        
        # 빌드된 정적 파일을 Nginx HTML 폴더로 복사
        COPY --from=build /app/dist /usr/share/nginx/html
        
        # Nginx 기본 설정 유지
        CMD ["nginx", "-g", "daemon off;"]
        ```
        
    - Docker Container 적재
        
        ```java
        docker run -d -p 80:80 --name frontend frontend
        ```
        

```json
{
	"name": "예측",
	"request": {
		"method": "POST",
		"header": [],
		"body": {
			"mode": "raw",
			"raw": "{\r\n    \"text\": \"진홍빛 불꽃 속에 잠든 암흑의 용이여, 그대의 표효로 내 눈 앞의 적을 무찔러다오.\"\r\n}",
			"options": {
				"raw": {
					"language": "json"
				}
			}
		},
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/voice_processing",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"voice_processing"
			]
		}
	},
	"response": []
},
{
	"name": "점수 산정",
	"request": {
		"method": "POST",
		"header": [],
		"body": {
			"mode": "raw",
			"raw": "{\r\n    \"text\": \"이동 속도를 높인다\"\r\n}",
			"options": {
				"raw": {
					"language": "json"
				}
			}
		},
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/score",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"score"
			]
		}
	},
	"response": []
},
{
	"name": "후보 사전 업데이트",
	"request": {
		"method": "PATCH",
		"header": [],
		"body": {
			"mode": "raw",
			"raw": "{\r\n    \"lemma\": \"환\",\r\n    \"pos\": \"NNP\",\r\n    \"base_score\": 2,\r\n    \"style_tags\": [],\r\n    \"style_weights\": {}\r\n}",
			"options": {
				"raw": {
					"language": "json"
				}
			}
		},
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/pending",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"pending"
			]
		}
	},
	"response": []
},
{
	"name": "후보 사전 조회",
	"request": {
		"method": "GET",
		"header": [],
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/pending",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"pending"
			],
			"query": [
				{
					"key": "query",
					"value": "치",
					"disabled": true
				}
			]
		}
	},
	"response": []
},
{
	"name": "후보 사전 승격",
	"request": {
		"method": "POST",
		"header": [],
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/pending/promote",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"pending",
				"promote"
			]
		}
	},
	"response": []
},
{
	"name": "본 사전 조회",
	"request": {
		"method": "GET",
		"header": [],
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/lexicon?query=치",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"lexicon"
			],
			"query": [
				{
					"key": "query",
					"value": "치"
				},
				{
					"key": "skip",
					"value": "0",
					"disabled": true
				},
				{
					"key": "take",
					"value": "100",
					"disabled": true
				}
			]
		}
	},
	"response": []
},
{
	"name": "본 사전 업데이트",
	"request": {
		"method": "PATCH",
		"header": [],
		"body": {
			"mode": "raw",
			"raw": "{\r\n    \"lemma\": \"연속\",\r\n    \"pos\": \"NNG\",\r\n    \"base_score\": 3,\r\n    \"style_tags\": [],\r\n    \"style_weights\": {}\r\n}",
			"options": {
				"raw": {
					"language": "json"
				}
			}
		},
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/lexicon",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"lexicon"
			]
		}
	},
	"response": []
},
{
	"name": "보호 구문 조회",
	"request": {
		"method": "GET",
		"header": [],
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/protected",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"protected"
			],
			"query": [
				{
					"key": "query",
					"value": "풍둔",
					"disabled": true
				}
			]
		}
	},
	"response": []
},
{
	"name": "보호 구문 업데이트",
	"request": {
		"method": "POST",
		"header": [],
		"body": {
			"mode": "raw",
			"raw": "{\r\n    \"lemma\": \"차크라\",\r\n    \"pos\": \"NNP\",\r\n    \"base_score\": 2,\r\n    \"style_tags\": [],\r\n    \"style_weights\": {}\r\n}",
			"options": {
				"raw": {
					"language": "json"
				}
			}
		},
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/protected",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"protected"
			]
		}
	},
	"response": []
},
{
	"name": "사전 저장",
	"request": {
		"method": "POST",
		"header": [],
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/compact",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"compact"
			]
		}
	},
	"response": []
},
{
	"name": "보호 구문 삭제",
	"request": {
		"method": "DELETE",
		"header": [],
		"url": {
			"raw": "https://j13e204.p.ssafy.io/api/Score/protected?term=풍둔",
			"protocol": "https",
			"host": [
				"j13e204",
				"p",
				"ssafy",
				"io"
			],
			"path": [
				"api",
				"Score",
				"protected"
			],
			"query": [
				{
					"key": "term",
					"value": "풍둔"
				}
			]
		}
	},
	"response": []
}
```