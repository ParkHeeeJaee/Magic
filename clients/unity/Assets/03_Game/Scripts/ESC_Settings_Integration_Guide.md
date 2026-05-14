# ESC Settings 시스템 통합 가이드

## 🎯 구현 완료 사항

### ✅ Phase 1: UIInGameMenu Singleton 패턴 적용
- **기존 UIInGameMenu.cs**: 이미 Singleton 패턴으로 구현되어 있음을 확인
- **새로운 InGameMenuUI.cs**: 네트워크 안전성을 포함한 개선된 버전 생성
- **네트워크 권한 체크**: HasInputAuthority 기반 안전성 보장

### ✅ Phase 2: SettingsManager 시스템 구현
- **경로**: `Assets/03_Game/Scripts/Settings/SettingsManager.cs`
- **기능**: 볼륨, 해상도, 그래픽 품질 설정 관리
- **저장**: PlayerPrefs를 사용한 영구 저장
- **UI 연동**: 드롭다운, 슬라이더, 토글 자동 설정

### ✅ Phase 3: EnhancedInputManager 구현
- **경로**: `Assets/04_Shared/Input/EnhancedInputManager.cs`
- **기능**: 기존 InputManager와 호환성 유지하면서 새로운 시스템 지원
- **네트워크 안전성**: InGameMenuUI의 HasInputAuthority 체크 연동
- **백워드 호환성**: 기존 UIInGameMenu와 병행 지원

### ✅ Phase 4: Canvas.prefab UI 구조 설계
- **문서**: `Assets/03_Game/Scripts/UI/CanvasUIStructure.md`
- **계층 구조**: 체계적인 UI 레이아웃 설계
- **컴포넌트 할당**: 모든 필요한 UI 요소 매핑
- **스타일 가이드**: 색상, 크기, 애니메이션 지침

### ✅ Phase 5: 검증 시스템 구현
- **경로**: `Assets/03_Game/Scripts/Testing/ESCSystemValidator.cs`
- **기능**: 전체 시스템 통합 검증 (개발 빌드에서만)
- **실시간 테스트**: F12 키로 재검증 가능
- **상세 결과**: GUI를 통한 실시간 검증 상태 확인

## 🚀 구현 순서

### 1단계: SettingsManager 생성
```bash
# Unity에서 실행:
1. Assets/03_Game/Scripts/Settings/ 폴더 생성
2. SettingsManager.cs 파일 추가
3. 빈 GameObject 생성 → "SettingsManager" 이름 지정
4. SettingsManager 컴포넌트 추가
5. AudioMixer 에셋 할당
```

### 2단계: Canvas.prefab 수정
```bash
# Canvas.prefab에서 실행:
1. 새로운 UI GameObject 생성 → "InGameMenuUI" 이름 지정
2. InGameMenuUI 컴포넌트 추가
3. CanvasUIStructure.md 참조하여 UI 계층 구조 생성
4. 모든 UI 요소를 InGameMenuUI 컴포넌트에 할당
5. SettingsManager GameObject를 Canvas 하위에 추가
```

### 3단계: InputManager 교체
```bash
# 씬에서 실행:
1. 기존 InputManager 비활성화 (삭제하지 말고 백업용으로 보관)
2. 새로운 빈 GameObject 생성 → "EnhancedInputManager" 이름 지정
3. EnhancedInputManager 컴포넌트 추가
4. DontDestroyOnLoad 설정 확인
```

### 4단계: 검증 시스템 추가
```bash
# 개발 빌드에서만:
1. Assets/03_Game/Scripts/Testing/ 폴더 생성
2. ESCSystemValidator.cs 파일 추가
3. 씬에 빈 GameObject 생성 → "ESCSystemValidator" 이름 지정
4. ESCSystemValidator 컴포넌트 추가
5. enableValidation = true, showDebugGUI = true 설정
```

## 🔧 설정 방법

### SettingsManager 설정
```csharp
// Unity Inspector에서:
- Default Master Volume: 0.8
- Default Effect Volume: 0.8
- Default Fullscreen: true
- Default Quality Level: 2 (Medium)
- Audio Mixer: MainAudioMixer 할당
```

### InGameMenuUI 설정
```csharp
// Unity Inspector에서 모든 UI 요소 할당:
- Menu Panel: MenuPanel GameObject
- Settings Panel: SettingsPanel GameObject
- Resume Button: ResumeButton
- Settings Button: SettingsButton
- Disconnect Button: DisconnectButton
- Back To Menu Button: BackToMenuButton
- Settings Back Button: BackButton
- Volume Slider: VolumeSlider
- Effect Volume Slider: EffectVolumeSlider
- Fullscreen Toggle: FullscreenToggle
- Resolution Dropdown: ResolutionDropdown
- Quality Dropdown: QualityDropdown
```

### EnhancedInputManager 설정
```csharp
// Unity Inspector에서:
- Enable Game Input: true
- Enable UI Input: true
// 나머지는 자동으로 찾아서 설정됨
```

## 🔍 테스트 방법

### 1. 기본 기능 테스트
```bash
1. Play 모드 진입
2. ESC 키 → 메뉴 열림 확인
3. 설정 버튼 → 설정 패널 열림 확인
4. 볼륨 슬라이더 조정 → 즉시 적용 확인
5. 해상도/품질 변경 → 즉시 적용 확인
6. ESC 키 → 메뉴 닫힘 확인
```

### 2. 네트워크 안전성 테스트
```bash
1. 멀티플레이어 빌드 실행
2. 로컬 플레이어: ESC → 메뉴 정상 작동 확인
3. 원격 플레이어: ESC → 메뉴 조작 불가 확인
4. Console에서 권한 경고 메시지 확인
```

### 3. 설정 영구 저장 테스트
```bash
1. 설정 변경 (볼륨, 해상도 등)
2. 게임 종료
3. 게임 재시작
4. 설정값 유지 확인
```

### 4. 자동 검증 테스트
```bash
1. Development 빌드에서 실행
2. F12 키로 검증 실행
3. GUI에서 모든 항목 PASS 확인
4. Console에서 상세 로그 확인
```

## ⚠️ 주의사항

### 네트워크 관련
- **중요**: Fusion 네트워킹에서 HasInputAuthority만 메뉴 조작 가능
- InGameMenuUI의 UpdateNetworkAuthority()가 매 프레임 권한 상태 체크
- 권한이 없는 플레이어는 Debug.LogWarning으로 알림

### 성능 관련
- SettingsManager는 DontDestroyOnLoad 싱글톤
- EnhancedInputManager도 DontDestroyOnLoad 싱글톤
- ESCSystemValidator는 개발 빌드에서만 활성화

### 호환성 관련
- 기존 UIInGameMenu와 병행 지원 (백워드 호환성)
- InputManager도 기존 버전과 병행 사용 가능
- 점진적 마이그레이션 지원

## 🐛 문제 해결

### ESC 키가 작동하지 않는 경우
```bash
1. EnhancedInputManager가 씬에 있는지 확인
2. enableUIInput = true인지 확인
3. InGameMenuUI Instance가 null이 아닌지 확인
4. F12 키로 검증 실행 → InputManager_DetectsMenu 항목 확인
```

### 설정이 저장되지 않는 경우
```bash
1. SettingsManager Instance가 null이 아닌지 확인
2. OnDestroy()에서 SaveSettings() 호출 확인
3. PlayerPrefs 쓰기 권한 확인
4. F12 키로 검증 실행 → Settings_SaveLoad_Works 항목 확인
```

### UI가 표시되지 않는 경우
```bash
1. Canvas.prefab에 InGameMenuUI 컴포넌트 추가 확인
2. MenuPanel, SettingsPanel 할당 확인
3. F12 키로 검증 실행 → UI 관련 항목들 확인
4. Canvas Render Mode가 Screen Space - Overlay인지 확인
```

### 네트워크에서 권한 문제
```bash
1. Player.cs의 Player.All 리스트가 정상 작동하는지 확인
2. HasInputAuthority 체크 로직 확인
3. F12 키로 검증 실행 → Network 관련 항목들 확인
4. Console에서 권한 관련 Warning 메시지 확인
```

## 📁 파일 구조

```
Assets/
├── 03_Game/Scripts/
│   ├── Settings/
│   │   └── SettingsManager.cs ✅
│   ├── UI/
│   │   ├── UIInGameMenu.cs (기존)
│   │   ├── InGameMenuUI.cs ✅ (새로운)
│   │   └── CanvasUIStructure.md ✅
│   ├── Testing/
│   │   └── ESCSystemValidator.cs ✅
│   └── ESC_Settings_Integration_Guide.md ✅ (이 파일)
└── 04_Shared/Input/
    ├── InputManager.cs (기존)
    └── EnhancedInputManager.cs ✅ (새로운)
```

## 🎉 구현 완료!

ESC Settings 시스템이 체계적으로 구현되었습니다. 이제 Unity에서 위의 설정 방법에 따라 구성하고 테스트하여 완전한 기능을 확인할 수 있습니다.

**핵심 특징**:
- ✅ 네트워크 안전성 보장 (HasInputAuthority)
- ✅ 설정값 영구 저장 (PlayerPrefs)
- ✅ 완전한 UI 시스템 (볼륨, 해상도, 품질)
- ✅ 백워드 호환성 (기존 시스템과 병행)
- ✅ 자동 검증 시스템 (개발 빌드)
- ✅ 완전한 문서화