using UnityEngine;

public class GameResolutionSettings : MonoBehaviour
{
    public int targetWidth = 1920;
    public int targetHeight = 1080;
    public FullScreenMode defaultFullScreenMode = FullScreenMode.ExclusiveFullScreen; // 또는 FullScreenMode.FullScreenWindow

    void Awake()
    {
        ApplyResolutionSettings();
    }

    // 선택 사항: 사용자가 설정 메뉴에서 변경할 수 있도록 하는 함수
    public void ApplyResolutionSettings()
    {
        // 1. 전체 화면 모드일 때는 OS의 해상도를 따르되, 게임은 16:9 비율 유지 (FixedAspectRatio 스크립트가 처리)
        //    Full Screen Mode는 Player Settings에서 기본값을 설정하거나, 여기서 직접 설정 가능.
        //    ExclusiveFullScreen: 가장 성능이 좋고 OS 기본 해상도 사용 (레터박스 생성 유리)
        //    FullScreenWindow: 테두리 없는 창 모드 (모니터 해상도 사용)
        //    Windowed: 창 모드
        Screen.fullScreenMode = defaultFullScreenMode;

        // 2. 창 모드일 때 1920x1080 고정 및 크기 조절 불가능하게 설정
        if (Screen.fullScreenMode == FullScreenMode.Windowed)
        {
            Screen.SetResolution(targetWidth, targetHeight, false); // 세 번째 인자 false는 전체 화면 아님 (창 모드)
            // Windows에서 창 크기 조절 불가능하게 만드는 것은 Unity API로 직접 지원하지 않습니다.
            // 하지만 SetResolution(width, height, false)를 통해 원하는 해상도로 고정하면
            // 사용자가 수동으로 창 크기를 변경하기 전까지는 유지됩니다.
            // *진정으로 크기 조절 불가능하게 하려면 Windows API를 호출해야 하는데, 이는 복잡합니다.
            //  일반적으로는 Player Settings에서 'Resizable Window' 체크를 해제하는 것으로 충분합니다.
        }
    }

    // 사용자가 '전체 화면'과 '창 모드'를 전환할 수 있는 UI가 있다면 사용할 함수
    public void ToggleFullScreen()
    {
        if (Screen.fullScreenMode == FullScreenMode.Windowed)
        {
            // 창 모드에서 전체 화면으로 전환
            Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, defaultFullScreenMode);
        }
        else
        {
            // 전체 화면에서 창 모드로 전환
            Screen.SetResolution(targetWidth, targetHeight, FullScreenMode.Windowed);
            // 창 모드로 전환 후, 창 크기 고정을 위해 Player Settings의 'Resizable Window' 설정을 따라감
        }
    }
}