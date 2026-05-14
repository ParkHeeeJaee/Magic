// Scripts/UI/LobbyCharacterDisplay.cs
using UnityEngine;
using UnityEngine.UI;
using Starter.ThirdPersonCharacter;

/// <summary>
/// 로비에서 선택된 캐릭터의 이미지를 표시하는 클래스.
/// GameDataManager에서 캐릭터 ID를 가져와 CharacterDatabase를 참조하여 이미지를 업데이트합니다.
/// </summary>
public class LobbyCharacterDisplay : MonoBehaviour
{
    // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 추가! ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
    // 이 스크립트가 어떤 컨텍스트(문맥)에서 사용되는지 구분하기 위한 열거형(enum)입니다.
    public enum DisplayContext { Lobby, MyPage }

    [Header("설정")]
    [Tooltip("이 이미지가 로비용인지, 마이페이지용인지 선택해주세요.")]
    public DisplayContext context = DisplayContext.Lobby; // 기본값은 로비
    // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲

    [Header("UI 연결")]
    [Tooltip("캐릭터 이미지를 표시할 UI Image 컴포넌트")]
    public Image characterDisplayImage;

    [Header("데이터베이스 연결")]
    [Tooltip("캐릭터 정보가 담긴 CharacterDatabase 에셋")]
    public CharacterDatabase characterDatabase;

    // 씬이나 오브젝트가 활성화될 때 호출
    private void OnEnable()
    {
        // GameDataManager의 캐릭터 변경 방송(OnCharacterChanged)을 구독합니다.
        // 방송이 울리면 UpdateCharacterImage 함수를 실행하라고 등록하는 것입니다.
        GameDataManager.OnCharacterChanged += UpdateCharacterImage;

        // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 줄 추가! ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
        // 패널이 활성화되는 순간, 현재 캐릭터 정보로 즉시 이미지를 새로고침합니다.
        UpdateCharacterImage();
        // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲
    }

    // 씬이나 오브젝트가 비활성화될 때 호출
    private void OnDisable()
    {
        // 구독을 해제합니다. 이걸 하지 않으면 메모리 누수가 발생할 수 있습니다.
        GameDataManager.OnCharacterChanged -= UpdateCharacterImage;
    }

    /// <summary>
    /// GameDataManager에서 현재 선택된 캐릭터 ID를 가져와 이미지를 업데이트합니다.
    /// (이 함수의 내용은 수정할 필요가 없습니다.)
    /// </summary>
    private void UpdateCharacterImage()
    {
        if (GameDataManager.Instance == null) return;
        if (characterDisplayImage == null || characterDatabase == null) return;

        // GameDataManager에서 선택된 캐릭터 ID를 가져옵니다.
        int selectedId = GameDataManager.Instance.selectedCharacterId;

        // 데이터베이스에서 해당 ID의 캐릭터 프로필을 찾습니다.
        var profile = characterDatabase.GetCharacterProfile(selectedId);

        if (profile != null)
        {
            // 1. 이미지를 변경합니다.
            characterDisplayImage.sprite = profile.lobbyImage;
            characterDisplayImage.enabled = true;

            // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 수정! ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
            // 설정된 context에 따라 다른 크기 값을 가져와 적용합니다.
            Vector2 targetSize;
            switch (context)
            {
                case DisplayContext.Lobby:
                    targetSize = profile.customLobbySize;
                    break;
                case DisplayContext.MyPage:
                    targetSize = profile.customMyPageSize;
                    break;
                default:
                    targetSize = profile.customLobbySize; // 혹시 모르니 기본값은 로비 크기
                    break;
            }
            characterDisplayImage.rectTransform.sizeDelta = targetSize;
            // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 수정 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲
        }
        else
        {
            // 해당 ID의 프로필이 데이터베이스에 없으면 이미지를 비활성화하고 경고를 출력합니다.
            characterDisplayImage.enabled = false;
            Debug.LogWarning($"[LobbyCharacterDisplay] CharacterDatabase에서 ID {selectedId}를 가진 캐릭터를 찾을 수 없습니다.");
        }
    }
}