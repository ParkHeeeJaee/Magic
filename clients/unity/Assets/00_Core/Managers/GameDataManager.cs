using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System; // Action을 사용하기 위해 추가
using Fusion;

/// <summary>
/// 게임 전반에 걸쳐 사용되는 데이터를 관리하는 싱글톤 매니저
/// 씬 전환 시에도 데이터가 유지되도록 DontDestroyOnLoad 적용
/// </summary>
public class GameDataManager : MonoBehaviour
{
    public static GameDataManager Instance { get; private set; }

    // 1. 캐릭터 변경 이벤트를 static으로 선언합니다.
    public static event Action OnCharacterChanged;
    
    [Header("플레이어 정보")]
    public string playerNickname = "";
    public bool isGuestLogin = false;

    [Header("플레이어 상세 정보 (로그인 시 저장)")]
    public int playerId;
    public string playerUUID = "";
    public int soloScore;
    public int soloWins;
    public int soloLosses;
    public int soloRank;
    public int teamScore;
    public int teamWins;
    public int teamLosses;
    public int teamRank;
    
    [Header("플레이어 상세 정보")]
    // 2. 기존 public 필드를 private으로 바꾸고 프로퍼티로 감쌉니다.
    private int _selectedCharacterId;
    public int selectedCharacterId
    {
        get => _selectedCharacterId;
        // 외부에서는 SetSelectedCharacterId 함수를 통해서만 값을 변경하도록 private set으로 설정
        private set
        {
            // 값이 실제로 변경되었을 때만 이벤트를 호출합니다.
            if (_selectedCharacterId != value)
            {
                _selectedCharacterId = value;
                OnCharacterChanged?.Invoke(); // "캐릭터 바뀌었다!" 라고 방송!
                Debug.Log($"[GameDataManager] 캐릭터 ID 변경됨: {_selectedCharacterId}");
            }
        }
    }

    // public int selectedCharacterId; // 선택된 캐릭터의 숫자 ID
    
    [Header("네트워크 정보")]
    public string roomName = "";
    public int maxPlayers = 2;
    public bool isPrivateRoom = false;
    
    [Header("방 목록 캐시")]
    private List<SessionInfo> _cachedRoomList = new List<SessionInfo>();
    private bool _isRoomListLoaded = false;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[GameDataManager] 싱글톤 인스턴스 생성됨, isGuestLogin: " + isGuestLogin);
        }
        else if (Instance != this)
        {
            Debug.Log("[GameDataManager] 중복 인스턴스 파괴됨");
            Destroy(gameObject);
        }
    }
    
    private void OnEnable()
    {
        // 씬 전환 시 중복 오브젝트 정리
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    
    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"🎮 씬 로드됨: {scene.name}");
        
        // 씬 로드 후 한 프레임 대기 후 정리 (오브젝트들이 완전히 로드될 때까지)
        StartCoroutine(CleanupAfterSceneLoad());
    }
    
    private System.Collections.IEnumerator CleanupAfterSceneLoad()
    {
        // 한 프레임 대기
        yield return null;
        
        Debug.Log("🧹 씬 로드 후 중복 오브젝트 정리 시작");
        
        // 중복된 AudioListener 정리
        CleanupDuplicateAudioListeners();
        
        // 중복된 EventSystem 정리
        CleanupDuplicateEventSystems();
        
        Debug.Log("✅ 중복 오브젝트 정리 완료");
    }
    
    /// <summary>
    /// 중복된 AudioListener 정리
    /// </summary>
    private void CleanupDuplicateAudioListeners()
    {
        var audioListeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        Debug.Log($"🔍 AudioListener 검색 결과: {audioListeners.Length}개 발견");
        
        if (audioListeners.Length > 1)
        {
            Debug.Log($"🧹 중복된 AudioListener 발견: {audioListeners.Length}개, 정리 중...");
            
            // 첫 번째 AudioListener만 남기고 나머지 제거
            for (int i = 1; i < audioListeners.Length; i++)
            {
                if (audioListeners[i] != null)
                {
                    Debug.Log($"🗑️ AudioListener 제거: {audioListeners[i].gameObject.name} (씬: {audioListeners[i].gameObject.scene.name})");
                    DestroyImmediate(audioListeners[i]);
                }
            }
            
            // 정리 후 다시 확인
            var remainingListeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            Debug.Log($"✅ AudioListener 정리 완료: {remainingListeners.Length}개 남음");
        }
        else
        {
            Debug.Log("✅ AudioListener 중복 없음");
        }
    }
    
    /// <summary>
    /// 중복된 EventSystem 정리
    /// </summary>
    private void CleanupDuplicateEventSystems()
    {
        var eventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
        Debug.Log($"🔍 EventSystem 검색 결과: {eventSystems.Length}개 발견");
        
        if (eventSystems.Length > 1)
        {
            Debug.Log($"🧹 중복된 EventSystem 발견: {eventSystems.Length}개, 정리 중...");
            
            // 첫 번째 EventSystem만 남기고 나머지 제거
            for (int i = 1; i < eventSystems.Length; i++)
            {
                if (eventSystems[i] != null)
                {
                    Debug.Log($"🗑️ EventSystem 제거: {eventSystems[i].gameObject.name} (씬: {eventSystems[i].gameObject.scene.name})");
                    DestroyImmediate(eventSystems[i].gameObject);
                }
            }
            
            // 정리 후 다시 확인
            var remainingEventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
            Debug.Log($"✅ EventSystem 정리 완료: {remainingEventSystems.Length}개 남음");
        }
        else
        {
            Debug.Log("✅ EventSystem 중복 없음");
        }
    }
    
    /// <summary>
    /// 게스트 로그인 시 닉네임을 자동 생성하고 저장
    /// </summary>
    public void SetGuestLogin()
    {
        Debug.Log("[GameDataManager] SetGuestLogin 호출됨, 기존 isGuestLogin: " + isGuestLogin);
        isGuestLogin = true;
        Debug.Log("[GameDataManager] SetGuestLogin 이후 isGuestLogin: " + isGuestLogin);
        playerNickname = "Guest" + UnityEngine.Random.Range(1000, 9999);
        Debug.Log($"🎮 게스트 로그인: {playerNickname}");
    }
    
    /// <summary>
    /// 일반 로그인 시 닉네임을 저장
    /// </summary>
    /// <param name="nickname">플레이어 닉네임</param>
    public void SetPlayerNickname(string nickname)
    {
        Debug.Log($"[GameDataManager] SetPlayerNickname 호출. isGuestLogin을 false로 변경합니다. (기존값: {isGuestLogin})");
        isGuestLogin = false;
        playerNickname = nickname;
        Debug.Log($"🎮 플레이어 로그인: {playerNickname}");
    }
    
    /// <summary>
    /// 로그인 시 받은 UserData 객체의 모든 정보를 저장합니다.
    /// </summary>
    /// <param name="userData">서버로부터 받은 사용자 데이터</param>
    public void SetAllUserData(UserData userData)
    {
        Debug.Log($"[GameDataManager] SetAllUserData 호출. isGuestLogin을 false로 변경합니다. (기존값: {isGuestLogin})");
        isGuestLogin = false;

        // UserData의 모든 필드를 GameDataManager의 변수에 할당
        playerId = userData.id;
        playerNickname = userData.nickname;
        playerUUID = userData.uuid;
        soloScore = userData.soloScore;
        soloWins = userData.soloWins;
        soloLosses = userData.soloLosses;
        soloRank = userData.soloRank;
        teamScore = userData.teamScore;
        teamWins = userData.teamWins;
        teamLosses = userData.teamLosses;
        teamRank = userData.teamRank;

        // ⭐ 추가된 로직: userData.character 값이 null이 아닌 경우에만 할당
        if (userData.character.HasValue)
        {
            // Nullable int의 값을 가져와 selectedCharacterId에 할당
            SetSelectedCharacterId(userData.character.Value);
            Debug.Log($"🎮 GameDataManager에 사용자 캐릭터 정보가 저장되었습니다: ID {selectedCharacterId}");
        }
        else
        {
            // character 값이 null인 경우, 기본값 또는 0으로 설정
            SetSelectedCharacterId(0); // 또는 기본 캐릭터 ID
            Debug.Log("⚠️ GameDataManager에 사용자 캐릭터 정보가 없습니다. 기본값으로 설정합니다.");
        }
        
        Debug.Log("🎮 GameDataManager에 모든 사용자 정보가 저장되었습니다.");
    }

    /// <summary>
    /// 룸 정보 설정
    /// </summary>
    /// <param name="room">룸 이름</param>
    /// <param name="maxPlayers">최대 플레이어 수</param>
    /// <param name="isPrivate">비밀방 여부</param>
    public void SetRoomInfo(string room, int maxPlayers = 2, bool isPrivate = false)
    {
        roomName = room;
        this.maxPlayers = maxPlayers;
        isPrivateRoom = isPrivate;
        Debug.Log($"🎮 룸 정보 설정: {roomName} (최대 {maxPlayers}명, 비밀방: {isPrivate})");
    }
    
    /// <summary>
    /// 현재 플레이어 정보를 문자열로 반환
    /// </summary>
    /// <returns>플레이어 정보 문자열</returns>
    public string GetPlayerInfo()
    {
        return $"{(isGuestLogin ? "게스트" : "회원")}: {playerNickname} (캐릭터: {selectedCharacterId}번)";
    }

    /// <summary>
    /// 외부에서 캐릭터 ID를 설정하기 위한 public 함수
    /// </summary>
    /// <param name="newId">새로운 캐릭터 ID</param>
    public void SetSelectedCharacterId(int newId)
    {
        // 프로퍼티의 set 접근자가 호출됩니다.
        selectedCharacterId = newId;
    }
    
    // ===== 방 목록 캐시 관련 메서드들 =====
    
    /// <summary>
    /// 방 목록을 캐시에 저장합니다
    /// </summary>
    /// <param name="roomList">저장할 방 목록</param>
    public void SetCachedRoomList(List<SessionInfo> roomList)
    {
        _cachedRoomList.Clear();
        if (roomList != null)
        {
            _cachedRoomList.AddRange(roomList);
        }
        _isRoomListLoaded = true;
        Debug.Log($"🏠 [GameDataManager] 방 목록 캐시됨: {_cachedRoomList.Count}개의 방");
    }
    
    /// <summary>
    /// 캐시된 방 목록을 반환합니다
    /// </summary>
    /// <returns>캐시된 방 목록</returns>
    public List<SessionInfo> GetCachedRoomList()
    {
        return new List<SessionInfo>(_cachedRoomList);
    }
    
    /// <summary>
    /// 방 목록이 로딩되었는지 확인합니다
    /// </summary>
    /// <returns>로딩 완료 여부</returns>
    public bool IsRoomListLoaded()
    {
        return _isRoomListLoaded;
    }
    
    /// <summary>
    /// 방 목록 캐시를 초기화합니다
    /// </summary>
    public void ClearRoomListCache()
    {
        _cachedRoomList.Clear();
        _isRoomListLoaded = false;
        Debug.Log("🏠 [GameDataManager] 방 목록 캐시 초기화됨");
    }
}
