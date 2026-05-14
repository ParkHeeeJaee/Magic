# 📱 Vivox 채팅 UI 설정 가이드

좌하단 배치 채팅 시스템 - Unity 6.2 + Photon Fusion + Vivox 16.6.2

## 🎯 빠른 설정 (5분)

### 1. 씬에 ChatCanvas 추가
1. **Assets/UI/Chat/ChatCanvas.prefab**을 씬에 드래그
2. Canvas 컴포넌트 확인:
   - **Render Mode**: Screen Space - Overlay
   - **Sort Order**: 100 (다른 UI 위에 표시)

### 2. SimpleChatUI 스크립트 연결
1. ChatCanvas GameObject에 **SimpleChatUI** 컴포넌트 추가
2. Inspector에서 다음 요소들을 연결:

```
📋 UI References:
├── Chat Panel → ChatCanvas/ChatPanel
├── Chat Scroll Rect → ChatCanvas/ChatPanel/ChatScrollView  
├── Chat Content → ChatCanvas/ChatPanel/ChatScrollView/Viewport/ChatContent
├── Chat Message Prefab → Assets/UI/Chat/ChatMessagePrefab.prefab
├── Message Input Field → ChatCanvas/ChatPanel/ChatInputArea/MessageInputField
├── Send Button → ChatCanvas/ChatPanel/ChatInputArea/SendButton  
└── Toggle Chat Button → ChatCanvas/ToggleChatButton
```

### 3. 키 바인딩 설정 (선택사항)
```
🎮 Chat Settings:
├── Toggle Chat Key: Return (기본값)
├── Send Message Key: Return (기본값) 
├── Show Chat On Start: false (기본값)
└── Max Visible Messages: 50 (기본값)
```

### 4. 색상 커스터마이징 (선택사항)
```
🎨 Message Styling:
├── Player Message Color: White (본인 메시지)
├── System Message Color: Yellow (시스템 메시지)
└── Other Player Color: Cyan (다른 플레이어)
```

## ✅ 테스트 방법

### 1. 빌드 & 플레이
1. **Play** 버튼 클릭
2. **T**키 또는 **Enter**키로 채팅창 열기
3. 메시지 입력 후 **Enter** 또는 **전송** 버튼 클릭

### 2. 테스트 명령어 (개발용)
게임 실행 중에 숫자키 테스트:
- **1키**: "안녕하세요! 👋" 전송
- **2키**: "음성 채팅 테스트 중입니다 🎤" 전송  
- **3키**: "3D 공간 음성이 잘 작동하나요? 🎯" 전송
- **4키**: 채팅 히스토리 초기화
- **5키**: 시스템 메시지 테스트

## 🎮 사용법

### 기본 조작
- **T키**: 채팅창 열기/닫기 (게임 중)
- **ESC키**: 채팅창 닫기 (열려있을 때)
- **Enter키**: 메시지 전송 (입력창에 포커스될 때)
- ⚠️ **Enter키는 게임 메뉴 토글**과 중복되므로 **T키 사용 권장**

### UI 특징
- **좌하단 고정**: 게임플레이 방해 최소화
- **자동 스크롤**: 새 메시지시 자동으로 아래로
- **입력 포커스**: 채팅창 열면 자동으로 입력창 활성화
- **메시지 제한**: 최대 50개 메시지 유지 (성능 최적화)

## 🔧 고급 설정

### 위치 조정
ChatCanvas의 ChatPanel RectTransform:
- **Anchor**: Bottom-Left (0, 0)
- **Position**: (20, 20) - 화면 가장자리 여백
- **Size**: (400, 300) - 채팅창 크기

### 성능 최적화
- **Max Visible Messages**: 메시지 수 제한 (기본: 50)
- **Object Pooling**: 메시지 프리팹 재사용
- **Auto Scroll**: 새 메시지만 스크롤 업데이트

### 멀티플레이어 연동
- **Fusion Room**: 자동으로 룸별 채널 생성
- **3D Spatial Audio**: 위치 기반 음성 채팅과 연동
- **Player Identification**: 플레이어별 색상 자동 구분

## 🎨 UI 구조

```
ChatCanvas (좌하단 배치)
├── ChatPanel (400x300) 📱
│   ├── ChatScrollView (메시지 영역) 📜
│   │   └── ChatContent (Vertical Layout)
│   │       └── [ChatMessagePrefab 인스턴스들] 💬
│   └── ChatInputArea (입력 영역) ⌨️
│       ├── MessageInputField (메시지 입력)
│       └── SendButton (전송 버튼)
└── ToggleChatButton (T) - 토글 버튼 🔘
```

## 🐛 문제 해결

### 채팅창이 보이지 않을 때
1. ChatPanel GameObject가 **Active**인지 확인
2. Canvas **Sort Order**가 다른 UI보다 높은지 확인  
3. SimpleChatUI **컴포넌트 연결** 확인

### 메시지가 전송되지 않을 때
1. **SimpleVivoxManager** 연결 확인
2. **Vivox 채널** 접속 상태 확인 (S키로 상태 체크)
3. **Console 로그** 확인

### 입력 포커스 문제
1. **EventSystem**이 씬에 있는지 확인
2. **Input Field** 설정 확인
3. 다른 UI와의 **포커스 충돌** 확인

## 🎯 추가 기능

### 향후 계획
- 📱 **모바일 최적화**: 터치 인터페이스
- 🌍 **다국어 지원**: 자동 번역 기능
- 📊 **채팅 필터링**: 욕설 필터, 스팸 방지
- 🎨 **테마 시스템**: 다크/라이트 모드
- 📁 **채팅 로그**: 메시지 기록 저장

프로젝트에 완벽히 통합된 채팅 UI가 준비되었습니다! 🎉