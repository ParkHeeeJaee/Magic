# Backend API 서버

## 📋 프로젝트 개요

이 프로젝트는 ASP.NET Core 8.0을 기반으로 한 백엔드 API 서버입니다. 사용자 인증, 친구 관리, 랭킹 시스템, 실시간 음성 처리 등의 기능을 제공합니다.

## 🏗️ 프로젝트 구조

```
backend/
├── Controllers/                 # API 엔드포인트 컨트롤러
│   ├── UserController.cs       # 사용자 관련 API
│   ├── FriendController.cs     # 친구 관리 API
│   ├── RankController.cs       # 랭킹 시스템 API
│   └── WeatherForecastController.cs
├── Services/                   # 비즈니스 로직 서비스
│   ├── Interfaces/            # 서비스 인터페이스
│   │   ├── IUserService.cs
│   │   ├── IFriendService.cs
│   │   ├── IRankingService.cs
│   │   ├── IJwtService.cs
│   │   └── IRedisService.cs
│   ├── UserService.cs         # 사용자 서비스 구현
│   ├── FriendService.cs       # 친구 서비스 구현
│   ├── RankingService.cs      # 랭킹 서비스 구현
│   ├── JwtService.cs          # JWT 토큰 서비스
│   ├── RedisService.cs        # Redis 캐시 서비스
│   ├── GrpcService.cs         # gRPC 통신 서비스
│   └── WebSocketAudioHandler.cs # WebSocket 음성 처리
├── Repository/                 # 데이터 접근 계층
│   ├── Interfaces/            # 리포지토리 인터페이스
│   │   ├── IUserRepository.cs
│   │   ├── IFriendRepository.cs
│   │   └── IRankingRepository.cs
│   ├── UserRepository.cs      # 사용자 데이터 접근
│   ├── FriendRepository.cs    # 친구 데이터 접근
│   └── RankingRepository.cs   # 랭킹 데이터 접근
├── Models/DTO/                # 데이터 전송 객체
│   ├── Auth/                  # 인증 관련 DTO
│   │   ├── TokenRefreshRequest.cs
│   │   └── TokenRefreshResponse.cs
│   ├── User/                  # 사용자 관련 DTO
│   │   ├── UserData.cs
│   │   ├── UserLoginRequest.cs
│   │   ├── UserLoginResponse.cs
│   │   ├── UserRegisterRequest.cs
│   │   ├── UserRegisterResponse.cs
│   │   ├── UserUpdateRequest.cs
│   │   └── UserUpdateResponse.cs
│   ├── Friend/                # 친구 관련 DTO
│   │   ├── FriendDto.cs
│   │   └── FriendRequestDto.cs
│   └── Ranking/               # 랭킹 관련 DTO
│       ├── SoloRankingResponse.cs
│       └── TeamRankingResponse.cs
├── Infrastructure/            # 인프라스트럭처 계층
│   ├── Persistence/           # 데이터베이스 관련
│   │   ├── ApplicationDbContext.cs # EF Core 컨텍스트
│   │   ├── User.cs            # 사용자 엔티티
│   │   ├── Friend.cs          # 친구 엔티티
│   │   ├── FriendRequest.cs   # 친구 요청 엔티티
│   │   ├── SoloRanking.cs     # 솔로 랭킹 엔티티
│   │   └── TeamRanking.cs     # 팀 랭킹 엔티티
│   └── Configurations/        # EF Core 설정
│       ├── UserConfiguration.cs
│       ├── FriendConfiguration.cs
│       ├── FriendRequestConfiguration.cs
│       ├── SoloRankingConfiguration.cs
│       └── TeamRankingConfiguration.cs
├── Protos/                    # gRPC 프로토콜 버퍼
│   └── stt.proto              # 음성 인식 프로토콜
├── Properties/                # 프로젝트 속성
│   └── launchSettings.json    # 실행 설정
├── Program.cs                 # 애플리케이션 진입점
├── appsettings.json          # 애플리케이션 설정
├── appsettings.Development.json # 개발 환경 설정
├── backend.csproj            # 프로젝트 파일
└── Dockerfile                # Docker 설정
```

## 📝 개발 가이드라인

### 네이밍 컨벤션
- **인터페이스**: `I{기능명}Service`, `I{기능명}Repository`
- **컨트롤러**: `{기능명}Controller`
- **DTO**: `{동작}{역할}Dto` (예: `UserLoginRequest`, `UserRegisterResponse`)
- **엔티티**: 데이터베이스 테이블과 1:1 매핑
- **비동기 메서드**: `{메서드명}Async`

### 설계 원칙
- **의존성 역전 원칙 (DIP)**: 인터페이스에 의존
- **단일 책임 원칙 (SRP)**: 각 클래스는 하나의 책임
- **개방-폐쇄 원칙 (OCP)**: 확장에는 열려있고 수정에는 닫혀있음