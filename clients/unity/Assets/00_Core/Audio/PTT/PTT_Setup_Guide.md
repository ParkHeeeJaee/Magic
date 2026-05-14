# 간단한 PTT 시스템 설정 가이드

## 🎯 목표
기존 GameManager를 유지하면서 간단한 PTT 기능만 추가하기

## 📋 설정 단계

### 1단계: GameManager 설정
1. **GameManager** GameObject 선택
2. **Inspector**에서 다음 설정:
   ```
   [Simple PTT]
   ✅ Use Simple PTT Only: true
   ✅ Disable Complex Chat Systems: true
   ```

### 2단계: PTT UI 생성
1. **Hierarchy** → 우클릭 → **UI** → **Canvas** (없는 경우)
2. **Canvas** 하위에 **빈 GameObject** 생성 → 이름: **PTTSystem**
3. **PTTSystem**에 다음 컴포넌트 추가:
   - `SimplePTTController`
   - `SimplePTTUI` (선택사항)

### 3단계: UI 요소 생성
```
Canvas
└── PTTSystem
    ├── PTTButton (UI > Button)
    │   └── Text ("PTT")
    ├── TalkingIndicator (UI > Image)
    └── StatusText (UI > Text)
```

### 4단계: 컴포넌트 연결

#### SimplePTTController 설정:
- **PTT Button**: PTTButton 드래그
- **Talking Indicator**: TalkingIndicator 드래그
- **Status Text**: StatusText 드래그
- **Enable Mouse PTT**: true (필수)
- **Mouse Button**: 0=좌클릭, 1=우클릭, 2=휠클릭

#### SimplePTTUI 설정 (자동):
1. **PTTSystem** 선택
2. **SimplePTTUI** 컴포넌트 우클릭
3. **Auto Setup UI Components** 클릭

## 🎮 사용 방법

### 마우스 PTT (유일한 방법) 🖱️
- **마우스 좌클릭** 누르고 있는 동안 말하기
- 마우스 버튼을 떼면 자동으로 중지
- Inspector에서 우클릭, 휠클릭으로 변경 가능

### 버튼 PTT
- **PTT 버튼** 클릭해서 토글
- 다시 클릭하면 중지

### 코드에서 제어
```csharp
// SimplePTTController 찾기
var ptt = FindFirstObjectByType<SimplePTTController>();

// PTT 제어
ptt.StartTalking();  // 시작
ptt.StopTalking();   // 중지
ptt.TogglePTT();     // 토글

// 상태 확인
bool isReady = ptt.IsServiceReady();
bool isTalking = ptt.IsTransmitting();
```

## 🔧 고급 설정

### VivoxPTTService 직접 사용
```csharp
// 가장 간단한 방법
VivoxPTTService.Instance.SetTransmit(true);  // 시작
VivoxPTTService.Instance.SetTransmit(false); // 중지

// 상태 확인
bool isReady = VivoxPTTService.Instance.IsReady;
bool isTalking = VivoxPTTService.Instance.IsTransmitting;
```

### 이벤트 구독
```csharp
void Start()
{
    VivoxPTTService.Instance.OnTransmitChanged += OnPTTChanged;
    VivoxPTTService.Instance.OnReadyChanged += OnPTTReady;
}

void OnPTTChanged(bool transmitting)
{
    Debug.Log($"PTT 상태: {(transmitting ? "말하는 중" : "대기 중")}");
}

void OnPTTReady(bool ready)
{
    Debug.Log($"PTT 준비: {(ready ? "사용 가능" : "연결 중")}");
}
```

## 🎨 UI 커스터마이징

### 버튼 색상 변경
```csharp
// SimplePTTUI에서 자동으로 처리되지만,
// 수동으로 설정하려면:

[SerializeField] private Color normalColor = Color.white;
[SerializeField] private Color talkingColor = Color.red;
```

### 상태 표시 텍스트
```csharp
// 자동 업데이트되는 메시지들:
// "초기화 중..."
// "연결 중..."
// "준비 완료"
// "🎤 말하는 중..."
```

## 🚀 즉시 사용 가능!

설정 완료 후:
1. **Play 버튼** 클릭
2. **마우스 좌클릭** 누르면 즉시 음성 전송
3. 다른 플레이어들이 실시간으로 들을 수 있음

## 🔍 문제 해결

### PTT가 작동하지 않는 경우
1. **Console** 확인: `[GameManager] 간단한 PTT 서비스 준비 완료`
2. **PTTSystem** GameObject가 **Scene**에 있는지 확인
3. **SimplePTTController** 컴포넌트가 추가되었는지 확인

### 디버그 정보
```csharp
// SimplePTTController 우클릭 → "Print PTT Status"
// Console에서 현재 상태 확인 가능
```

## ✅ 완료!

이제 **간단하고 깔끔한 PTT 시스템**이 준비되었습니다!