// Scripts/Data/CharacterDatabase.cs
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 캐릭터 관련 데이터를 저장하는 ScriptableObject.
/// 에셋 메뉴에서 생성하여 캐릭터 정보를 관리할 수 있습니다.
/// </summary>
[CreateAssetMenu(fileName = "CharacterDatabase", menuName = "Game/Character Database")]
public class CharacterDatabase : ScriptableObject
{
    [System.Serializable]
    public class CharacterProfile
    {
        public int id; // GameDataManager의 selectedCharacterId와 일치할 ID
        public string characterName;
        public Sprite lobbyImage; // 로비 화면에 표시될 캐릭터 이미지
        
        // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 추가! ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
        [Tooltip("로비에 표시될 때 적용할 이미지의 맞춤 너비와 높이입니다.")]
        public Vector2 customLobbySize = new Vector2(500, 800); // 기본값을 설정해두면 편리합니다.

        // ▼▼▼▼▼▼▼▼▼▼▼▼▼ [ 이 부분 추가! ] ▼▼▼▼▼▼▼▼▼▼▼▼▼
        [Tooltip("마이페이지에 표시될 때 적용할 이미지의 맞춤 너비와 높이입니다.")]
        public Vector2 customMyPageSize = new Vector2(300, 480); // 마이페이지는 보통 더 작으므로 기본값을 다르게 설정
        // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲
        // ▲▲▲▲▲▲▲▲▲▲▲▲▲ [ 여기까지 추가 ] ▲▲▲▲▲▲▲▲▲▲▲▲▲
        // public GameObject characterPrefab; // 추후 인게임 캐릭터 프리팹도 연결 가능
    }

    // 인스펙터에서 관리할 캐릭터 프로필 리스트
    public List<CharacterProfile> characters;

    /// <summary>
    /// ID를 기반으로 해당하는 캐릭터 프로필 정보를 찾아 반환합니다.
    /// </summary>
    /// <param name="id">찾을 캐릭터의 ID</param>
    /// <returns>해당하는 캐릭터 프로필. 없으면 null을 반환합니다.</returns>
    public CharacterProfile GetCharacterProfile(int id)
    {
        // Linq를 사용해 간결하게 검색
        return characters.FirstOrDefault(profile => profile.id == id);
    }
}