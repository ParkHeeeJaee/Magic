using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using Fusion.Sockets;
using UnityEngine.SceneManagement;

/// <summary>
/// LobbyScene에서 PHOTON 서버에 연결하고 게임을 시작하는 런처
/// </summary>
public class GameLauncher : MonoBehaviour, INetworkRunnerCallbacks
{
    [Header("네트워크 설정")]
    public NetworkRunner runnerPrefab;
    public string gameModeIdentifier = "DefaultGame";
    public int maxPlayerCount = 2;
    
    [Header("UI 매니저")]
    public LobbyUIManager uiManager;
    
    private NetworkRunner _runnerInstance;
    private bool _isConnecting = false;
    
    // 로비 세션 목록 캐시
    private List<SessionInfo> _cachedSessionList = new List<SessionInfo>();
    
    private void Start()
    {
        // 먼저 중복 오브젝트 정리
        CleanupDuplicateComponents();
        
        InitializeUI();
        
        // 로그인 상태 확인은 LobbyUIManager에서 먼저 처리되므로 여기서는 제거
        // 포톤 서버 연결 상태 확인은 로그인된 상태에서만 필요
        
        // 로비 연결 확인 및 연결
        StartCoroutine(ConnectToLobbyIfNeeded());
    }
    
    
    /// <summary>
    /// 중복된 컴포넌트들을 정리
    /// </summary>
    private void CleanupDuplicateComponents()
    {
        Debug.Log("🧹 LobbyScene에서 중복 오브젝트 정리 시작");
        
        // 중복된 AudioListener 정리
        var audioListeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (audioListeners.Length > 1)
        {
            Debug.Log($"🧹 중복된 AudioListener 발견: {audioListeners.Length}개, 정리 중...");
            
            // 첫 번째 AudioListener만 남기고 나머지 제거
            for (int i = 1; i < audioListeners.Length; i++)
            {
                if (audioListeners[i] != null)
                {
                    Debug.Log($"🗑️ AudioListener 제거: {audioListeners[i].gameObject.name}");
                    DestroyImmediate(audioListeners[i]);
                }
            }
        }
        
        // 중복된 EventSystem 정리
        var eventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);
        if (eventSystems.Length > 1)
        {
            Debug.Log($"🧹 중복된 EventSystem 발견: {eventSystems.Length}개, 정리 중...");
            
            // 첫 번째 EventSystem만 남기고 나머지 제거
            for (int i = 1; i < eventSystems.Length; i++)
            {
                if (eventSystems[i] != null)
                {
                    Debug.Log($"🗑️ EventSystem 제거: {eventSystems[i].gameObject.name}");
                    DestroyImmediate(eventSystems[i].gameObject);
                }
            }
        }
        
        Debug.Log("✅ LobbyScene 중복 오브젝트 정리 완료");
    }
    
    /// <summary>
    /// UI 초기화
    /// </summary>
    private void InitializeUI()
    {
        // UI 매니저가 없으면 자동으로 찾기
        if (uiManager == null)
        {
            uiManager = FindFirstObjectByType<LobbyUIManager>();
        }
        
        if (uiManager != null)
        {
            // 초기 상태 설정 (연결 상태는 나중에 확인)
            uiManager.SetStatusText("로비 씬 로드 중...");
            uiManager.SetButtonsInteractable(false);
        }
        else
        {
            Debug.LogWarning("⚠️ LobbyUIManager를 찾을 수 없습니다. 기존 UI를 사용하세요.");
        }
    }
    
    /// <summary>
    /// 필요한 경우 로비에 연결
    /// </summary>
    private IEnumerator ConnectToLobbyIfNeeded()
    {
        yield return new WaitForSeconds(0.5f); // UI 초기화 대기
        
        // GameDataManager 확인
        if (GameDataManager.Instance == null)
        {
            Debug.Log("❌ GameDataManager가 없어 로비 연결을 건너뜁니다.");
            yield break;
        }
        
        // 기존 NetworkRunner가 있는지 확인
        NetworkRunner existingRunner = FindAnyObjectByType<NetworkRunner>();
        if (existingRunner != null && existingRunner.IsRunning)
        {
            Debug.Log("✅ 기존 NetworkRunner가 이미 실행 중입니다.");
            _runnerInstance = existingRunner;
            
            // 기존 Runner에 콜백 추가
            _runnerInstance.AddCallbacks(this);
            
            // 캐시된 방 목록을 바로 로드
            LoadCachedRoomList();
            
            if (uiManager != null)
            {
                uiManager.SetStatusText("로비에 연결됨");
                uiManager.SetButtonsInteractable(true);
                
                // 🔥 핵심: 기존 Runner가 있을 때도 즉시 캐시된 방 목록 표시
                StartCoroutine(ForceDisplayCachedRooms());
            }
            yield break;
        }
        
        // 새로 로비에 연결
        Debug.Log("🏠 로비에 연결 중...");
        if (uiManager != null)
        {
            uiManager.SetStatusText("로비에 연결 중...");
        }
        
        // NetworkRunner 프리팹 확인
        if (runnerPrefab == null)
        {
            runnerPrefab = Resources.Load<NetworkRunner>("Runner");
            if (runnerPrefab == null)
            {
                Debug.LogError("❌ NetworkRunner 프리팹을 찾을 수 없습니다!");
                if (uiManager != null)
                {
                    uiManager.SetStatusText("NetworkRunner 프리팹을 찾을 수 없습니다!");
                }
                yield break;
            }
        }
        
        // NetworkRunner 인스턴스 생성
        _runnerInstance = Instantiate(runnerPrefab);
        DontDestroyOnLoad(_runnerInstance);
        
        // 콜백 설정
        _runnerInstance.AddCallbacks(this);
        
        // 로비에 연결
        var joinLobbyTask = _runnerInstance.JoinSessionLobby(SessionLobby.Shared, null);
        
        // 연결 완료까지 대기
        while (!joinLobbyTask.IsCompleted)
        {
            yield return new WaitForSeconds(0.1f);
        }
        
        if (joinLobbyTask.Result.Ok)
        {
            Debug.Log("✅ 로비에 연결 성공!");
            if (uiManager != null)
            {
                uiManager.SetStatusText("로비에 연결됨");
                uiManager.SetButtonsInteractable(true);
            }
            
            // 🔥 핵심: 로비 연결 성공 후 즉시 캐시된 방 목록 로드
            LoadCachedRoomList();
        }
        else
        {
            Debug.LogError($"❌ 로비 연결 실패: {joinLobbyTask.Result.ShutdownReason}");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"로비 연결 실패: {joinLobbyTask.Result.ShutdownReason}");
            }
        }
    }
    
    
    /// <summary>
    /// 빠른 매칭 버튼 클릭 시 호출
    /// </summary>
    public void OnQuickMatchClicked()
    {
        Debug.Log("🎮 빠른 매칭 시작...");
        if (uiManager != null)
        {
            uiManager.SetStatusText("빠른 매칭 중...");
            uiManager.SetButtonsInteractable(false);
        }
        
        StartCoroutine(JoinRandomRoom());
    }
    
    /// <summary>
    /// 방 생성 버튼 클릭 시 호출
    /// </summary>
    public void OnCreateRoomClicked()
    {
        Debug.Log("🎮 방 생성 중...");
        if (uiManager != null)
        {
            uiManager.SetStatusText("방 생성 중...");
            uiManager.SetButtonsInteractable(false);
        }
        
        StartCoroutine(CreateRoom());
    }
    
    /// <summary>
    /// 방 참여 버튼 클릭 시 호출
    /// </summary>
    public void OnJoinRoomClicked()
    {
        Debug.Log("🎮 방 목록 조회 중...");
        if (uiManager != null)
        {
            uiManager.SetStatusText("방 목록 조회 중...");
        }
        // 방 목록 UI는 별도 컴포넌트에서 처리됨
    }
    
    /// <summary>
    /// 방 이름으로 방에 참여
    /// </summary>
    /// <param name="roomName">참여할 방 이름</param>
    public void JoinRoomByName(string roomName)
    {
        Debug.Log($"🎮 방 참여 시도: {roomName}");
        StartCoroutine(JoinRoomByNameCoroutine(roomName));
    }
    
    /// <summary>
    /// 방 이름으로 방에 참여하는 코루틴
    /// </summary>
    /// <param name="roomName">참여할 방 이름</param>
    private IEnumerator JoinRoomByNameCoroutine(string roomName)
    {
        Debug.Log($"🎮 방 참여 시작: {roomName}");
        
        if (uiManager != null)
        {
            uiManager.SetStatusText($"방 '{roomName}' 참여 시도 중...");
        }
        
        // 방 존재 여부 사전 확인 (공개방만)
        SessionInfo targetSession = GetSessionInfoByName(roomName);
        if (targetSession != null)
        {
            // 공개방인 경우 사전 검증
            if (!targetSession.IsOpen)
            {
                Debug.LogError($"❌ 방 참여 불가 (닫혀있음): {roomName}");
                OnRoomJoinFailed("해당 방은 현재 참여할 수 없습니다.");
                yield break;
            }
            
            if (targetSession.PlayerCount >= targetSession.MaxPlayers)
            {
                Debug.LogError($"❌ 방이 가득 참: {roomName} ({targetSession.PlayerCount}/{targetSession.MaxPlayers})");
                OnRoomJoinFailed("해당 방은 가득 차서 참여할 수 없습니다.");
                yield break;
            }
            
            Debug.Log($"✅ 공개방 참여 가능 확인됨: {roomName}");
        }
        else
        {
            // 캐시에 없으면 비밀방일 가능성이 있으므로 직접 참여 시도
            Debug.Log($"🔒 비밀방 참여 시도: {roomName}");
        }
        
        // NetworkRunner 프리팹 로드
        if (runnerPrefab == null)
        {
            Debug.LogError("❌ NetworkRunner 프리팹이 설정되지 않았습니다!");
            OnRoomJoinFailed("시스템 오류가 발생했습니다.");
            yield break;
        }
        
        // 기존 NetworkRunner 인스턴스가 있으면 재사용
        if (_runnerInstance != null && _runnerInstance.IsRunning)
        {
            Debug.Log("✅ 기존 NetworkRunner 재사용");
        }
        else
        {
            // 기존 NetworkRunner 인스턴스가 있으면 정리
            if (_runnerInstance != null)
            {
                Debug.Log("🧹 기존 NetworkRunner 정리 중...");
                if (_runnerInstance.IsRunning)
                {
                    _runnerInstance.Shutdown();
                }
                _runnerInstance = null;
            }
            
            // 새로운 NetworkRunner 인스턴스 생성
            _runnerInstance = Instantiate(runnerPrefab);
            _runnerInstance.name = "NetworkRunner_JoinRoom";
            DontDestroyOnLoad(_runnerInstance); // 씬 전환 시에도 유지
        }
        
        // NetworkSceneInfo 설정 (기존 UIGameMenu 방식 적용)
        var sceneInfo = new NetworkSceneInfo();
        // GameScene을 NetworkRunner로 로드하도록 설정
        sceneInfo.AddSceneRef(SceneRef.FromIndex(2)); // GameScene은 빌드 인덱스 2번
        // 로딩창을 위한 설정
        var nsm = _runnerInstance.GetComponent<NetworkSceneManagerDefault>()
          ?? _runnerInstance.gameObject.AddComponent<NetworkSceneManagerDefault>();
        var bridge = FindAnyObjectByType<FusionCallbacksBridge>()
                     ?? new GameObject("FusionCallbacksBridge").AddComponent<FusionCallbacksBridge>();
        DontDestroyOnLoad(bridge.gameObject);
        _runnerInstance.AddCallbacks(bridge);

        // NetworkRunner 초기화
        var startGameArgs = new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = roomName,
            PlayerCount = maxPlayerCount,
            Scene = sceneInfo, // NetworkSceneInfo 사용으로 Host/Client 씬 동기화
            SessionProperties = new Dictionary<string, SessionProperty> {["GameMode"] = "ThirdPersonCharacter" },
            SceneManager = nsm,

        };
        
        Debug.Log($"🎮 NetworkRunner 시작: {roomName}");
        LoadingOverlay.Show("방에 입장 중…");

        // NetworkRunner 시작
        var result = _runnerInstance.StartGame(startGameArgs);
        
        // 비동기 결과 대기
        yield return new WaitUntil(() => result.IsCompleted);
        
        if (result.Result.Ok)
        {
            Debug.Log($"✅ NetworkRunner 시작 성공: {roomName}");
            
            // 연결 성공까지 대기
            float timeout = 10f; // 10초 타임아웃
            float elapsedTime = 0f;
            
            while (elapsedTime < timeout)
            {
                if (_runnerInstance.IsRunning && _runnerInstance.IsConnectedToServer)
                {
                    Debug.Log($"✅ 방 참여 성공: {roomName}");
                    OnRoomJoinedSuccessfully();
                    yield break;
                }
                
                elapsedTime += 0.1f;
                yield return new WaitForSeconds(0.1f);
            }
            
            // 타임아웃 발생
            Debug.LogError($"❌ 방 참여 타임아웃: {roomName}");
            OnRoomJoinFailed("방 참여 시간이 초과되었습니다. 다시 시도해 주세요.");
        }
        else
        {
            Debug.LogError($"❌ NetworkRunner 시작 실패: {result.Result.ShutdownReason}");
            
            // ShutdownReason에 따른 구체적인 오류 메시지
            string errorMessage = result.Result.ShutdownReason switch
            {
                ShutdownReason.GameNotFound => "해당하는 방을 찾을 수 없습니다.",
                ShutdownReason.GameClosed => "해당 방은 현재 참여할 수 없습니다.",
                ShutdownReason.GameIsFull => "해당 방은 가득 차서 참여할 수 없습니다.",
                ShutdownReason.InvalidArguments => "방 이름이 올바르지 않습니다.",
                _ => $"방 참여 실패: {result.Result.ShutdownReason}"
            };
            
            OnRoomJoinFailed(errorMessage);
        }
    }
    
    /// <summary>
    /// 방 참여 성공 시 호출
    /// </summary>
    private void OnRoomJoinedSuccessfully()
    {
        Debug.Log("✅ 방 참여 성공");

        // 🔥 핵심: NetworkRunner 상태 재확인
        if (_runnerInstance != null)
        {
            Debug.Log($"✅ 방 참여 후 NetworkRunner 상태: IsRunning={_runnerInstance.IsRunning}, IsConnected={_runnerInstance.IsConnectedToServer}");
            Debug.Log($"✅ NetworkRunner 이름: {_runnerInstance.name}");
            
            // DontDestroyOnLoad 재확인
            if (_runnerInstance.gameObject.scene.name != "DontDestroyOnLoad")
            {
                Debug.LogWarning("⚠️ NetworkRunner가 DontDestroyOnLoad에 설정되지 않음 - 다시 설정");
                DontDestroyOnLoad(_runnerInstance);
            }
        }
        else
        {
            Debug.LogError("❌ 방 참여 성공 후 NetworkRunner가 null입니다!");
            if (uiManager != null)
            {
                uiManager.SetStatusText("NetworkRunner 오류: 방 참여 실패");
            }
            return;
        }

        if (uiManager != null)
        {
            uiManager.SetStatusText("방 참여 성공! 게임으로 이동 중...");
        }

        // JoinRoomPopUp에 성공 알림
        var joinRoomPopUp = FindFirstObjectByType<JoinRoomPopUp>();
        if (joinRoomPopUp != null)
        {
            joinRoomPopUp.OnRoomJoinedSuccessfully();
        }

        // NetworkSceneInfo에 의해 씬이 자동으로 로드됨 - 수동 로딩 불필요
        Debug.Log("🎮 NetworkSceneInfo에 의한 자동 씬 로딩 대기 중...");
    }
    
    /// <summary>
    /// 방 참여 실패 시 호출
    /// </summary>
    /// <param name="errorMessage">에러 메시지</param>
    private void OnRoomJoinFailed(string errorMessage)
    {
        LoadingOverlay.Hide(true);
        Debug.LogError($"❌ 방 참여 실패: {errorMessage}");
        
        if (uiManager != null)
        {
            uiManager.SetStatusText($"해당하는 방을 찾을 수 없습니다.");
        }
        
        // JoinRoomPopUp에 실패 알림
        var joinRoomPopUp = FindFirstObjectByType<JoinRoomPopUp>();
        if (joinRoomPopUp != null)
        {
            joinRoomPopUp.OnRoomJoinFailed("해당하는 방을 찾을 수 없습니다.");
        }
        
        // NetworkRunner 정리
        if (_runnerInstance != null)
        {
            _runnerInstance.Shutdown();
            _runnerInstance = null;
        }
    }
    
    /// <summary>
    /// 랜덤 룸에 참여하는 코루틴 (개선된 버전: 기존 룸 찾기, 없으면 생성)
    /// </summary>
    private IEnumerator JoinRandomRoom()
    {
        Debug.Log("🎮 빠른 참가 시작: 기존 방 찾기 중...");
        
        // 1단계: 참가 가능한 기존 방 찾기
        SessionInfo availableRoom = FindAvailableRoom();
        
        if (availableRoom != null)
        {
            Debug.Log($"✅ 참가 가능한 방 발견: {availableRoom.Name} ({availableRoom.PlayerCount}/{availableRoom.MaxPlayers})");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"방 '{availableRoom.Name}' 참여 중...");
            }
            
            // 기존 방에 참여
            yield return StartCoroutine(JoinExistingRoom(availableRoom));
        }
        else
        {
            Debug.Log("🔍 참가 가능한 방이 없음. 새 방 생성 중...");
            if (uiManager != null)
            {
                uiManager.SetStatusText("새 방 생성 중...");
            }
            
            // 새 방 생성
            yield return StartCoroutine(CreateNewRoom());
        }
    }
    
    /// <summary>
    /// 참가 가능한 방을 찾는 메서드
    /// </summary>
    /// <returns>참가 가능한 방 정보 (없으면 null)</returns>
    private SessionInfo FindAvailableRoom()
    {
        Debug.Log($"🔍 참가 가능한 방 검색 중... (캐시된 방 수: {_cachedSessionList.Count})");
        
        foreach (var session in _cachedSessionList)
        {
            // 방이 열려있고, 가득 차지 않았으며, 공개방인지 확인
            if (session.IsOpen && session.IsVisible && 
                session.PlayerCount < session.MaxPlayers)
            {
                Debug.Log($"✅ 참가 가능한 방 발견: {session.Name} ({session.PlayerCount}/{session.MaxPlayers})");
                return session;
            }
        }
        
        Debug.Log("❌ 참가 가능한 방이 없습니다.");
        return null;
    }
    
    /// <summary>
    /// 기존 방에 참여하는 코루틴
    /// </summary>
    /// <param name="session">참여할 방의 세션 정보</param>
    private IEnumerator JoinExistingRoom(SessionInfo session)
    {
        // NetworkRunner 프리팹 로드
        if (runnerPrefab == null)
        {
            runnerPrefab = Resources.Load<NetworkRunner>("Runner");
            if (runnerPrefab == null)
            {
                Debug.LogError("❌ NetworkRunner 프리팹을 찾을 수 없습니다!");
                if (uiManager != null)
                {
                    uiManager.SetStatusText("NetworkRunner 프리팹을 찾을 수 없습니다!");
                    uiManager.SetButtonsInteractable(true);
                }
                yield break;
            }
        }
        
        // 기존 Runner 인스턴스가 있으면 재사용
        if (_runnerInstance != null && _runnerInstance.IsRunning)
        {
            Debug.Log("✅ 기존 NetworkRunner 재사용");
        }
        else
        {
            // 기존 Runner 인스턴스 정리
            if (_runnerInstance != null)
            {
                Debug.Log("🧹 기존 NetworkRunner 정리 중...");
                if (_runnerInstance.IsRunning)
                {
                    _runnerInstance.Shutdown();
                }
                Destroy(_runnerInstance.gameObject);
                _runnerInstance = null;
            }
            
            // 새로운 Runner 인스턴스 생성
            _runnerInstance = Instantiate(runnerPrefab);
            DontDestroyOnLoad(_runnerInstance); // 씬 전환 시에도 유지
        }
        
        // 플레이어 이름 설정
        string playerName = GameDataManager.Instance != null ? GameDataManager.Instance.playerNickname : "Player" + UnityEngine.Random.Range(1000, 9999);
        PlayerPrefs.SetString("PlayerName", playerName);
        
        // NetworkSceneInfo 설정
        var sceneInfo = new NetworkSceneInfo();
        sceneInfo.AddSceneRef(SceneRef.FromIndex(2)); // GameScene은 빌드 인덱스 2번
        var nsm = _runnerInstance.GetComponent<NetworkSceneManagerDefault>()
          ?? _runnerInstance.gameObject.AddComponent<NetworkSceneManagerDefault>();
        
        // 기존 방에 참여
        var joinTask = _runnerInstance.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = session.Name,
            Scene = sceneInfo,
            SessionProperties = new Dictionary<string, SessionProperty> 
            {
                ["GameMode"] = gameModeIdentifier
            },
            SceneManager = nsm,
        });

        LoadingOverlay.Show("방에 입장 중…");
        
        while (!joinTask.IsCompleted)
        {
            yield return new WaitForSeconds(0.1f);
        }
        
        if (joinTask.Result.Ok)
        {
            Debug.Log($"✅ 기존 방 '{session.Name}' 참여 성공!");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"방 '{session.Name}' 참여 완료");
                uiManager.ShowRoomPanel();
            }
            
            // 룸 정보 저장
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.SetRoomInfo(session.Name, session.MaxPlayers);
            }
        }
        else
        {
            LoadingOverlay.Hide(true);
            Debug.LogError($"❌ 기존 방 참여 실패: {joinTask.Result.ShutdownReason}");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"방 참여 실패: {joinTask.Result.ShutdownReason}");
                uiManager.SetButtonsInteractable(true);
            }
        }
    }
    
    /// <summary>
    /// 새 방을 생성하는 코루틴
    /// </summary>
    private IEnumerator CreateNewRoom()
    {
        // NetworkRunner 프리팹 로드
        if (runnerPrefab == null)
        {
            runnerPrefab = Resources.Load<NetworkRunner>("Runner");
            if (runnerPrefab == null)
            {
                Debug.LogError("❌ NetworkRunner 프리팹을 찾을 수 없습니다!");
                if (uiManager != null)
                {
                    uiManager.SetStatusText("NetworkRunner 프리팹을 찾을 수 없습니다!");
                    uiManager.SetButtonsInteractable(true);
                }
                yield break;
            }
        }
        
        // 기존 Runner 인스턴스가 있으면 재사용
        if (_runnerInstance != null && _runnerInstance.IsRunning)
        {
            Debug.Log("✅ 기존 NetworkRunner 재사용");
        }
        else
        {
            // 기존 Runner 인스턴스 정리
            if (_runnerInstance != null)
            {
                Debug.Log("🧹 기존 NetworkRunner 정리 중...");
                if (_runnerInstance.IsRunning)
                {
                    _runnerInstance.Shutdown();
                }
                Destroy(_runnerInstance.gameObject);
                _runnerInstance = null;
            }
            
            // 새로운 Runner 인스턴스 생성
            _runnerInstance = Instantiate(runnerPrefab);
            DontDestroyOnLoad(_runnerInstance); // 씬 전환 시에도 유지
        }
        
        // 플레이어 이름 설정
        string playerName = GameDataManager.Instance != null ? GameDataManager.Instance.playerNickname : "Player" + UnityEngine.Random.Range(1000, 9999);
        PlayerPrefs.SetString("PlayerName", playerName);
        
        // 🔥 핵심: Room_XXXX 형식으로 랜덤 방 이름 생성
        string randomRoomName = "Room_" + UnityEngine.Random.Range(1000, 9999);
        Debug.Log($"🎮 새 방 생성: {randomRoomName}");

        // NetworkSceneInfo 설정
        var sceneInfo = new NetworkSceneInfo();
        sceneInfo.AddSceneRef(SceneRef.FromIndex(2)); // GameScene은 빌드 인덱스 2번
        var nsm = _runnerInstance.GetComponent<NetworkSceneManagerDefault>()
          ?? _runnerInstance.gameObject.AddComponent<NetworkSceneManagerDefault>();
        
        var startGameArgs = new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = randomRoomName,
            PlayerCount = maxPlayerCount,
            Scene = sceneInfo,
            SessionProperties = new System.Collections.Generic.Dictionary<string, SessionProperty>
            {
                ["GameMode"] = gameModeIdentifier,
                ["IsOpen"] = true,
                ["IsVisible"] = true
            },
            SceneManager = nsm,
        };

        LoadingOverlay.Show("새 방 생성 중…");
        var startTask = _runnerInstance.StartGame(startGameArgs);
        
        while (!startTask.IsCompleted)
        {
            yield return new WaitForSeconds(0.1f);
        }
        
        if (startTask.Result.Ok)
        {
            string actualRoomName = _runnerInstance.SessionInfo?.Name ?? randomRoomName;
            Debug.Log($"✅ 새 방 생성 성공: {actualRoomName}");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"새 방 생성 성공: {actualRoomName}");
                uiManager.ShowRoomPanel();
            }
            
            // 룸 정보 저장
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.SetRoomInfo(actualRoomName, maxPlayerCount);
            }
            
            Debug.Log("🎮 새 방 생성 완료 - NetworkSceneInfo에 의한 자동 씬 로딩 대기 중...");
        }
        else
        {
            LoadingOverlay.Hide(true);
            Debug.LogError($"❌ 새 방 생성 실패: {startTask.Result.ShutdownReason}");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"새 방 생성 실패: {startTask.Result.ShutdownReason}");
                uiManager.SetButtonsInteractable(true);
            }
        }
    }
    
    /// <summary>
    /// 새 룸을 생성하는 코루틴
    /// </summary>
    private IEnumerator CreateRoom()
    {
        // GameDataManager에서 사용자가 입력한 방 이름을 가져옴
        var roomName = GameDataManager.Instance != null ? GameDataManager.Instance.roomName : "Room_" + UnityEngine.Random.Range(1000, 9999);
        
        // 방 이름이 비어있으면 기본 이름 생성
        if (string.IsNullOrEmpty(roomName))
        {
            roomName = "Room_" + UnityEngine.Random.Range(1000, 9999);
        }
        
        // NetworkRunner 프리팹 로드
        if (runnerPrefab == null)
        {
            runnerPrefab = Resources.Load<NetworkRunner>("Runner");
            if (runnerPrefab == null)
            {
                Debug.LogError("❌ NetworkRunner 프리팹을 찾을 수 없습니다!");
                if (uiManager != null)
                {
                    uiManager.SetStatusText("NetworkRunner 프리팹을 찾을 수 없습니다!");
                    uiManager.SetButtonsInteractable(true);
                }
                yield break;
            }
        }
        
        // 기존 Runner 인스턴스가 있으면 재사용
        if (_runnerInstance != null && _runnerInstance.IsRunning)
        {
            Debug.Log("✅ 기존 NetworkRunner 재사용");
        }
        else
        {
            // 기존 Runner 인스턴스 정리
            if (_runnerInstance != null)
            {
                Debug.Log("🧹 기존 NetworkRunner 정리 중...");
                if (_runnerInstance.IsRunning)
                {
                    _runnerInstance.Shutdown();
                }
                Destroy(_runnerInstance.gameObject);
                _runnerInstance = null;
            }
            
            // 새로운 Runner 인스턴스 생성
            _runnerInstance = Instantiate(runnerPrefab);
            DontDestroyOnLoad(_runnerInstance); // 씬 전환 시에도 유지
        }
        
        // 플레이어 이름 설정
        string playerName = GameDataManager.Instance != null ? GameDataManager.Instance.playerNickname : "Player" + UnityEngine.Random.Range(1000, 9999);
        PlayerPrefs.SetString("PlayerName", playerName);
        
        // 비밀방 설정 가져오기
        bool isPrivateRoom = GameDataManager.Instance != null ? GameDataManager.Instance.isPrivateRoom : false;

        // NetworkSceneInfo 설정 (기존 UIGameMenu 방식 적용)
        var sceneInfo = new NetworkSceneInfo();
        // GameScene을 NetworkRunner로 로드하도록 설정
        sceneInfo.AddSceneRef(SceneRef.FromIndex(2)); // GameScene은 빌드 인덱스 2번
        // 로딩창을 위한 설정
        var nsm = _runnerInstance.GetComponent<NetworkSceneManagerDefault>()
          ?? _runnerInstance.gameObject.AddComponent<NetworkSceneManagerDefault>();
        var startGameArgs = new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = roomName,
            PlayerCount = maxPlayerCount,
            Scene = sceneInfo, // NetworkSceneInfo 사용으로 Host/Client 씬 동기화
            IsVisible = !isPrivateRoom, // 비밀방이면 false (보이지 않음), 공개방이면 true (보임)
            IsOpen = true, // 방 참여 가능
            SessionProperties = new System.Collections.Generic.Dictionary<string, SessionProperty>
            {
                ["GameMode"] = gameModeIdentifier
            },
            SceneManager = nsm,
        };

        LoadingOverlay.Show("방에 입장 중…");
        var startTask = _runnerInstance.StartGame(startGameArgs);
        
        while (!startTask.IsCompleted)
        {
            yield return new WaitForSeconds(0.1f);
        }
        
        if (startTask.Result.Ok)
        {
            Debug.Log($"✅ 룸 생성 성공: {roomName} (비밀방: {isPrivateRoom})");
            if (uiManager != null)
            {
                string roomType = isPrivateRoom ? "비밀방" : "공개방";
                uiManager.SetStatusText($"룸 생성 성공: {roomName} ({roomType})");
                uiManager.ShowRoomPanel();
            }
            
            // 룸 정보 저장
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.SetRoomInfo(roomName, maxPlayerCount, isPrivateRoom);
            }
            
            // NetworkSceneInfo에 의해 씬이 자동으로 로드됨
            Debug.Log("🎮 방 생성 완료 - NetworkSceneInfo에 의한 자동 씬 로딩 대기 중...");
        }
        else
        {
            LoadingOverlay.Hide(true);
            Debug.LogError($"❌ 룸 생성 실패: {startTask.Result.ShutdownReason}");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"룸 생성 실패: {startTask.Result.ShutdownReason}");
                uiManager.SetButtonsInteractable(true);
            }
        }
    }
    
    
    
    /// <summary>
    /// 게임 씬으로 전환하는 메서드
    /// </summary>
    private void LoadGameScene()
    {
        Debug.Log("🎮 게임 씬으로 전환 중...");
        if (uiManager != null)
        {
            uiManager.SetStatusText("게임 씬으로 전환 중...");
        }
        
        // 🔥 핵심: NetworkRunner 상태 확인 및 안전한 씬 전환
        if (_runnerInstance != null)
        {
            Debug.Log($"✅ NetworkRunner 상태 확인: IsRunning={_runnerInstance.IsRunning}, IsConnected={_runnerInstance.IsConnectedToServer}");
            Debug.Log($"✅ NetworkRunner 이름: {_runnerInstance.name}");
            
            // NetworkRunner가 DontDestroyOnLoad로 설정되어 있는지 확인
            if (_runnerInstance.gameObject.scene.name == "DontDestroyOnLoad")
            {
                Debug.Log("✅ NetworkRunner가 DontDestroyOnLoad에 올바르게 설정됨");
            }
            else
            {
                Debug.LogWarning("⚠️ NetworkRunner가 DontDestroyOnLoad에 설정되지 않음 - 다시 설정");
                DontDestroyOnLoad(_runnerInstance);
            }
        }
        else
        {
            Debug.LogError("❌ NetworkRunner가 null입니다! 씬 전환을 중단합니다.");
            if (uiManager != null)
            {
                uiManager.SetStatusText("NetworkRunner 오류: 씬 전환 실패");
            }
            return;
        }
        
        // 게임 씬 이름 가져오기 (LobbyUIManager에서 설정된 값 사용)
        string gameSceneName = "GameScene"; // 기본값
        if (uiManager != null)
        {
            // LobbyUIManager의 gameSceneName 필드 사용
            var gameSceneNameField = uiManager.GetType().GetField("gameSceneName", 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (gameSceneNameField != null)
            {
                gameSceneName = (string)gameSceneNameField.GetValue(uiManager);
            }
        }
        
        Debug.Log($"🎮 게임 씬 로드: {gameSceneName}");
        SceneManager.LoadScene(gameSceneName);
    }
    
    /// <summary>
    /// 포톤 서버 연결을 해제하는 메서드 (개선된 버전)
    /// </summary>
    public void DisconnectFromPhoton()
    {
        Debug.Log("🔌 GameLauncher: 포톤 서버 연결 해제 시작");
        
        // 1. 내부 NetworkRunner 인스턴스 정리
        if (_runnerInstance != null && _runnerInstance.IsRunning)
        {
            Debug.Log("🔌 GameLauncher: 내부 NetworkRunner Shutdown 호출");
            _runnerInstance.Shutdown();
            _runnerInstance = null;
        }
        
        // 2. 씬의 모든 NetworkRunner 정리
        NetworkRunner[] allRunners = FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None);
        Debug.Log($"🔍 GameLauncher: 발견된 NetworkRunner 개수: {allRunners.Length}");
        
        foreach (var runner in allRunners)
        {
            if (runner != null && runner.IsRunning)
            {
                Debug.Log($"🔌 GameLauncher: NetworkRunner Shutdown 호출 - {runner.name}");
                runner.Shutdown();
            }
        }
        
        Debug.Log("✅ GameLauncher: 포톤 서버 연결 해제 요청 완료");
    }
    
    /// <summary>
    /// 포톤 서버 연결 해제가 완료될 때까지 대기하는 코루틴
    /// </summary>
    public IEnumerator WaitForDisconnection()
    {
        float timeout = 5f; // 5초 타임아웃
        float elapsedTime = 0f;
        
        while (elapsedTime < timeout)
        {
            bool anyRunnerStillRunning = false;
            
            // 현재 실행 중인 NetworkRunner가 있는지 확인
            NetworkRunner[] currentRunners = FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None);
            foreach (var runner in currentRunners)
            {
                if (runner != null && runner.IsRunning)
                {
                    anyRunnerStillRunning = true;
                    break;
                }
            }
            
            if (!anyRunnerStillRunning)
            {
                Debug.Log("✅ GameLauncher: 모든 NetworkRunner가 완전히 종료됨");
                yield break;
            }
            
            elapsedTime += 0.1f;
            yield return new WaitForSeconds(0.1f);
        }
        
        if (elapsedTime >= timeout)
        {
            Debug.LogWarning("⚠️ GameLauncher: NetworkRunner 종료 타임아웃");
        }
    }
    
    /// <summary>
    /// 현재 존재하는 방 목록을 가져오는 메서드
    /// </summary>
    /// <returns>방 이름 목록</returns>
    public System.Collections.Generic.List<string> GetExistingRoomNames()
    {
        var roomNames = new System.Collections.Generic.List<string>();
        
        try
        {
            // 캐시된 세션 목록에서 방 이름들 가져오기
            foreach (var session in _cachedSessionList)
            {
                if (!string.IsNullOrEmpty(session.Name))
                {
                    roomNames.Add(session.Name);
                }
            }
            
            Debug.Log($"🔍 현재 존재하는 방 목록: {string.Join(", ", roomNames)} (총 {roomNames.Count}개)");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 방 목록 조회 중 오류 발생: {e.Message}");
        }
        
        return roomNames;
    }
    
    /// <summary>
    /// 특정 방 이름이 이미 존재하는지 확인하는 메서드
    /// </summary>
    /// <param name="roomName">확인할 방 이름</param>
    /// <returns>존재하면 true, 존재하지 않으면 false</returns>
    public bool IsRoomNameExists(string roomName)
    {
        if (string.IsNullOrEmpty(roomName))
        {
            return false;
        }
        
        var existingRooms = GetExistingRoomNames();
        
        // 대소문자 구분 없이 비교
        foreach (string existingRoom in existingRooms)
        {
            if (string.Equals(roomName, existingRoom, System.StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log($"🔍 방 이름 중복 발견: {roomName}");
                return true;
            }
        }
        
        Debug.Log($"✅ 방 이름 사용 가능: {roomName}");
        return false;
    }
    
    /// <summary>
    /// 캐시된 방 목록을 로드하여 UI에 표시하는 메서드
    /// </summary>
    private void LoadCachedRoomList()
    {
        if (GameDataManager.Instance != null && GameDataManager.Instance.IsRoomListLoaded())
        {
            List<SessionInfo> cachedRooms = GameDataManager.Instance.GetCachedRoomList();
            Debug.Log($"🏠 [GameLauncher] 캐시된 방 목록 로드: {cachedRooms.Count}개의 방");
            
            // 캐시된 방 목록을 내부 캐시에도 저장
            _cachedSessionList.Clear();
            _cachedSessionList.AddRange(cachedRooms);
            
            // UI 업데이트
            if (uiManager != null)
            {
                uiManager.OnSessionListUpdated(cachedRooms);
            }
        }
        else
        {
            Debug.Log("🏠 [GameLauncher] 캐시된 방 목록이 없습니다.");
            // 빈 리스트로 UI 초기화
            if (uiManager != null)
            {
                uiManager.OnSessionListUpdated(new List<SessionInfo>());
            }
        }
    }
    
    /// <summary>
    /// 특정 방 이름의 세션 정보를 가져오는 메서드
    /// </summary>
    /// <param name="roomName">찾을 방 이름</param>
    /// <returns>세션 정보 (없으면 null)</returns>
    public SessionInfo GetSessionInfoByName(string roomName)
    {
        if (string.IsNullOrEmpty(roomName))
        {
            return null;
        }
        
        foreach (var session in _cachedSessionList)
        {
            if (string.Equals(roomName, session.Name, System.StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log($"🔍 방 세션 정보 발견: {roomName} (공개방: {session.IsVisible}, 참여가능: {session.IsOpen})");
                return session;
            }
        }
        
        Debug.Log($"❌ 방 세션 정보를 찾을 수 없음: {roomName}");
        return null;
    }
    
    /// <summary>
    /// 비동기로 방 이름 존재 여부를 확인하는 메서드
    /// </summary>
    /// <param name="roomName">확인할 방 이름</param>
    /// <param name="callback">결과를 받을 콜백 함수</param>
    public void CheckRoomNameExistsAsync(string roomName, System.Action<bool> callback)
    {
        if (callback == null)
        {
            Debug.LogError("❌ 콜백 함수가 null입니다!");
            return;
        }
        
        StartCoroutine(CheckRoomNameExistsCoroutine(roomName, callback));
    }
    
    /// <summary>
    /// 방 이름 존재 여부를 비동기로 확인하는 코루틴
    /// </summary>
    /// <param name="roomName">확인할 방 이름</param>
    /// <param name="callback">결과를 받을 콜백 함수</param>
    private System.Collections.IEnumerator CheckRoomNameExistsCoroutine(string roomName, System.Action<bool> callback)
    {
        Debug.Log($"🔍 방 이름 중복 확인 시작: {roomName}");
        
        // 잠시 대기 (네트워크 상태 안정화)
        yield return new WaitForSeconds(0.1f);
        
        bool exists = IsRoomNameExists(roomName);
        
        Debug.Log($"🔍 방 이름 중복 확인 완료: {roomName} -> {(exists ? "존재함" : "사용 가능")}");
        
        callback?.Invoke(exists);
    }

    private void OnDestroy()
    {
        Debug.Log("🔌 GameLauncher OnDestroy 호출");
        
        // NetworkRunner 정리 (DontDestroyOnLoad로 설정된 경우에만)
        if (_runnerInstance != null)
        {
            // DontDestroyOnLoad로 설정된 NetworkRunner는 씬 전환 시 파괴하지 않음
            if (_runnerInstance.gameObject.scene.name == "DontDestroyOnLoad")
            {
                Debug.Log("✅ NetworkRunner가 DontDestroyOnLoad에 있음 - 파괴하지 않음");
                // NetworkRunner는 GameManager에서 관리하도록 함
            }
            else
            {
                Debug.Log("🧹 NetworkRunner 정리 중...");
                if (_runnerInstance.IsRunning)
                {
                    _runnerInstance.Shutdown();
                }
                Destroy(_runnerInstance.gameObject);
            }
            _runnerInstance = null;
        }
    }
    
    /// <summary>
    /// 특정 방에 참여하는 메서드
    /// </summary>
    /// <param name="session">참여할 방의 세션 정보</param>
    public void JoinSpecificRoom(SessionInfo session)
    {
        if (_isConnecting)
        {
            Debug.LogWarning("⚠️ 이미 연결 중입니다. 잠시 후 다시 시도해주세요.");
            return;
        }
        
        Debug.Log($"🎮 특정 방 참여 시도: {session.Name}");
        if (uiManager != null)
        {
            uiManager.SetStatusText($"방 '{session.Name}' 참여 중...");
        }
        
        StartCoroutine(JoinSpecificRoomCoroutine(session));
    }
    
    /// <summary>
    /// 특정 방 참여를 처리하는 코루틴
    /// </summary>
    private IEnumerator JoinSpecificRoomCoroutine(SessionInfo session)
    {
        _isConnecting = true;
        
        // 기존 NetworkRunner가 있으면 재사용
        if (_runnerInstance != null && _runnerInstance.IsRunning)
        {
            Debug.Log("✅ 기존 NetworkRunner 재사용");
        }
        else
        {
            // 기존 NetworkRunner 정리
            if (_runnerInstance != null)
            {
                Debug.Log("🧹 기존 NetworkRunner 정리 중...");
                if (_runnerInstance.IsRunning)
                {
                    _runnerInstance.Shutdown();
                }
                Destroy(_runnerInstance.gameObject);
                _runnerInstance = null;
            }
            
            yield return new WaitForSeconds(0.5f);
            
            // NetworkRunner 생성
            if (runnerPrefab == null)
            {
                Debug.LogError("❌ NetworkRunner 프리팹이 설정되지 않았습니다!");
                _isConnecting = false;
                yield break;
            }
            
            _runnerInstance = Instantiate(runnerPrefab);
            DontDestroyOnLoad(_runnerInstance);
        }
        
        // 콜백 등록
        _runnerInstance.AddCallbacks(this);
        
        // NetworkSceneInfo 설정 (기존 UIGameMenu 방식 적용)
        var sceneInfo = new NetworkSceneInfo();
        // GameScene을 NetworkRunner로 로드하도록 설정
        sceneInfo.AddSceneRef(SceneRef.FromIndex(2)); // GameScene은 빌드 인덱스 2번
        // 로딩창을 위한 설정
        var nsm = _runnerInstance.GetComponent<NetworkSceneManagerDefault>()
          ?? _runnerInstance.gameObject.AddComponent<NetworkSceneManagerDefault>();
        // 방 참여 시도
        var joinTask = _runnerInstance.StartGame(new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = session.Name,
            Scene = sceneInfo, // NetworkSceneInfo 사용으로 Host/Client 씬 동기화
            SessionProperties = new Dictionary<string, SessionProperty> {["GameMode"] = "ThirdPersonCharacter"},
            SceneManager = nsm,
        });

        LoadingOverlay.Show("방에 입장 중...");
        // Task 완료까지 대기
        yield return new WaitUntil(() => joinTask.IsCompleted);
        
        if (joinTask.Result.Ok)
        {
            Debug.Log($"✅ 방 '{session.Name}' 참여 성공!");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"방 '{session.Name}' 참여 완료");
                uiManager.ShowRoomPanel(); // 방 패널로 전환
            }
        }
        else
        {
            LoadingOverlay.Hide(true);
            Debug.LogError($"❌ 방 '{session.Name}' 참여 실패: {joinTask.Result.ShutdownReason}");
            if (uiManager != null)
            {
                uiManager.SetStatusText($"방 참여 실패: {joinTask.Result.ShutdownReason}");
            }
        }
        
        _isConnecting = false;
    }
    
    // ===== INetworkRunnerCallbacks 구현 =====
    
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"👤 플레이어 참여: {player}");
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"👤 플레이어 퇴장: {player}");
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        // 로비에서는 입력 처리가 필요하지 않음
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
        // 로비에서는 입력 처리가 필요하지 않음
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"🔌 NetworkRunner 종료: {shutdownReason}");
        _isConnecting = false;
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("🌐 서버에 연결됨");
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Debug.Log($"🔌 서버 연결 해제: {reason}");
        _isConnecting = false;
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        Debug.Log("🔗 연결 요청");
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        Debug.LogError($"❌ 연결 실패: {reason}");
        _isConnecting = false;
    }

    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
    {
        // 로비에서는 시뮬레이션 메시지 처리가 필요하지 않음
    }

    /// <summary>
    /// 로비에서 세션 목록이 업데이트될 때 호출되는 콜백
    /// </summary>
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        Debug.Log($"🏠 GameLauncher: 로비 세션 목록 업데이트: {sessionList.Count}개의 세션");
        
        // 세션 목록 캐시 업데이트
        _cachedSessionList.Clear();
        if (sessionList != null)
        {
            _cachedSessionList.AddRange(sessionList);
        }
        
        // GameDataManager에도 캐시 저장
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.SetCachedRoomList(sessionList);
        }
        
        // LobbyUIManager에 방 목록 업데이트 요청 (지연 실행)
        if (uiManager != null)
        {
            // UI 업데이트를 다음 프레임으로 지연
            StartCoroutine(DelayedUIUpdate(sessionList));
        }
        
        // 콘솔에도 방 목록 출력 (디버깅용)
        if (sessionList.Count > 0)
        {
            Debug.Log("📋 === 현재 로비의 방 목록 ===");
            for (int i = 0; i < sessionList.Count; i++)
            {
                var session = sessionList[i];
                Debug.Log($"방 {i + 1}: {session.Name}");
                Debug.Log($"  - 플레이어 수: {session.PlayerCount}/{session.MaxPlayers}");
                Debug.Log($"  - 공개방: {session.IsVisible}");
                Debug.Log($"  - 참여 가능: {session.IsOpen}");
                Debug.Log("  ---");
            }
            Debug.Log("📋 === 방 목록 끝 ===");
        }
    }
    
    /// <summary>
    /// UI 업데이트를 지연시키는 코루틴
    /// </summary>
    private System.Collections.IEnumerator DelayedUIUpdate(List<SessionInfo> sessionList)
    {
        // 한 프레임 대기
        yield return new WaitForEndOfFrame();
        
        // UI 업데이트 실행
        if (uiManager != null)
        {
            Debug.Log("🔄 GameLauncher: 지연된 UI 업데이트 실행");
            uiManager.OnSessionListUpdated(sessionList);
        }
    }
    
    /// <summary>
    /// 캐시된 방 목록을 강제로 표시하는 코루틴
    /// </summary>
    private System.Collections.IEnumerator ForceDisplayCachedRooms()
    {
        Debug.Log("🚀 GameLauncher: 캐시된 방 목록 강제 표시 시작");
        
        // UI가 완전히 초기화될 때까지 잠시 대기
        yield return new WaitForSeconds(0.3f);
        
        // 캐시된 방 목록이 있으면 즉시 표시
        if (_cachedSessionList.Count > 0)
        {
            Debug.Log($"✅ GameLauncher: {_cachedSessionList.Count}개의 캐시된 방 목록을 즉시 표시");
            if (uiManager != null)
            {
                uiManager.OnSessionListUpdated(_cachedSessionList);
            }
        }
        else
        {
            Debug.Log("📋 GameLauncher: 캐시된 방 목록이 없습니다");
        }
    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
        Debug.Log("인증 응답");
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
        Debug.Log("호스트 마이그레이션");
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
    {
        // 로비에서는 신뢰할 수 있는 데이터 처리가 필요하지 않음
    }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {
        // 로비에서는 신뢰할 수 있는 데이터 처리가 필요하지 않음
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        Debug.Log("씬 로드 완료");
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        Debug.Log("씬 로드 시작");
    }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        // 로비에서는 AOI 처리가 필요하지 않음
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        // 로비에서는 AOI 처리가 필요하지 않음
    }
}