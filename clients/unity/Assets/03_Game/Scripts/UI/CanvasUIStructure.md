# Canvas.prefab UI Structure for ESC Settings System

## Required UI Hierarchy

```
Canvas (Root)
├── CastingBarSlider (Existing)
├── InGameMenuUI (NEW)
│   ├── MenuPanel
│   │   ├── Background (Image)
│   │   ├── Title (Text: "일시정지")
│   │   ├── ButtonContainer (Vertical Layout Group)
│   │   │   ├── ResumeButton (Button: "게임 재개")
│   │   │   ├── SettingsButton (Button: "설정")
│   │   │   ├── DisconnectButton (Button: "연결 해제")
│   │   │   └── BackToMenuButton (Button: "메인 메뉴")
│   │   └── CloseButton (Button: "X")
│   └── SettingsPanel
│       ├── Background (Image)
│       ├── Title (Text: "설정")
│       ├── ScrollView
│       │   └── Content (Vertical Layout Group)
│       │       ├── AudioSection
│       │       │   ├── SectionTitle (Text: "오디오")
│       │       │   ├── MasterVolumeContainer
│       │       │   │   ├── Label (Text: "마스터 볼륨")
│       │       │   │   └── VolumeSlider (Slider)
│       │       │   └── EffectVolumeContainer
│       │       │       ├── Label (Text: "효과음 볼륨")
│       │       │       └── EffectVolumeSlider (Slider)
│       │       ├── VideoSection
│       │       │   ├── SectionTitle (Text: "비디오")
│       │       │   ├── FullscreenContainer
│       │       │   │   ├── Label (Text: "전체화면")
│       │       │   │   └── FullscreenToggle (Toggle)
│       │       │   ├── ResolutionContainer
│       │       │   │   ├── Label (Text: "해상도")
│       │       │   │   └── ResolutionDropdown (Dropdown)
│       │       │   └── QualityContainer
│       │       │       ├── Label (Text: "그래픽 품질")
│       │       │       └── QualityDropdown (Dropdown)
│       │       └── ButtonContainer
│       │           ├── ResetButton (Button: "기본값 복원")
│       │           └── ApplyButton (Button: "적용")
│       └── BackButton (Button: "뒤로")
└── SettingsManager (GameObject with SettingsManager component)
```

## Component Assignments

### InGameMenuUI GameObject
- **Component**: InGameMenuUI script
- **Menu Panel**: Assign MenuPanel GameObject
- **Settings Panel**: Assign SettingsPanel GameObject
- **Resume Button**: Assign ResumeButton
- **Settings Button**: Assign SettingsButton
- **Disconnect Button**: Assign DisconnectButton
- **Back To Menu Button**: Assign BackToMenuButton
- **Settings Back Button**: Assign BackButton from SettingsPanel
- **Volume Slider**: Assign VolumeSlider
- **Effect Volume Slider**: Assign EffectVolumeSlider
- **Fullscreen Toggle**: Assign FullscreenToggle
- **Resolution Dropdown**: Assign ResolutionDropdown
- **Quality Dropdown**: Assign QualityDropdown

### SettingsManager GameObject
- **Component**: SettingsManager script
- **Audio Mixer**: Assign main AudioMixer asset

## UI Styling Guidelines

### Colors
- **Background**: Dark semi-transparent (RGBA: 0, 0, 0, 200)
- **Panel Background**: Dark solid (RGBA: 40, 40, 40, 255)
- **Button Normal**: Medium gray (RGBA: 80, 80, 80, 255)
- **Button Highlight**: Light gray (RGBA: 120, 120, 120, 255)
- **Text**: White (RGBA: 255, 255, 255, 255)

### Layout
- **Panel Size**: 400x600 pixels
- **Button Size**: 300x40 pixels
- **Spacing**: 10 pixels between elements
- **Padding**: 20 pixels on all sides
- **Font Size**: 16pt for labels, 14pt for buttons

### Animation (Optional)
- **Menu Open**: Fade in + scale from 0.8 to 1.0
- **Menu Close**: Fade out + scale from 1.0 to 0.8
- **Duration**: 0.3 seconds
- **Easing**: Ease Out Cubic

## Integration Notes

1. **Network Safety**: InGameMenuUI includes HasInputAuthority checks
2. **Input Management**: EnhancedInputManager handles ESC key processing
3. **Settings Persistence**: SettingsManager saves to PlayerPrefs
4. **Event System**: Uses GameEvents for menu state notifications
5. **Accessibility**: All interactive elements should be keyboard navigable

## Testing Checklist

- [ ] ESC key opens/closes menu
- [ ] Only local player can control menu
- [ ] Settings save and load correctly
- [ ] All buttons function properly
- [ ] Audio settings apply immediately
- [ ] Video settings apply immediately
- [ ] Game pauses when menu is open
- [ ] Game resumes when menu is closed
- [ ] Settings persist between sessions