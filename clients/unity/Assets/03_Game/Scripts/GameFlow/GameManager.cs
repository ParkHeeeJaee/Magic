using UnityEngine;
using Fusion;
using Fusion.Sockets;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Reflection;
using Fusion.Addons.SimpleKCC;
using Starter.Shared.Net;

namespace Starter.ThirdPersonCharacter
{
	/// <summary>
	/// Handles player connections (spawning of Player instances).
	/// Cleaned up version with simple PTT support only.
	/// </summary>
	public sealed class GameManager : NetworkBehaviour, INetworkRunnerCallbacks
	{
		public NetworkObject PlayerPrefab;
		public float SpawnRadius = 3f;

		[Header("Character Prefabs")]
		[Tooltip("캐릭터 ID에 따른 프리팹 배열 (ID 1: HeeJae, ID 2: Player, ID 3: Player 1)")]
		public NetworkObject[] CharacterPrefabs;


		[Header("Chat Integration")]
		[SerializeField] private bool initializeVivoxOnStart = true;
		[SerializeField] private NetworkObject NetworkChatPrefab;

		[Header("Simple PTT")]
		[SerializeField] private bool useSimplePTTOnly = true;
		[SerializeField] private bool disableComplexChatSystems = true;

		[Header("Player Connection Limits")]
		[SerializeField] private bool enforcePlayerLimit = true;
		

		[SerializeField] private Transform spawnPointsContainer;

		// 플레이어 수 추적
		private int connectedPlayerCount = 0;
		private Coroutine _winByDefaultCoroutine;

		// NetworkRunner 생성 중복 방지
		private bool isCreatingNewRunner = false;

		/// <summary>
		/// 캐릭터 ID에 따라 적절한 프리팹을 반환합니다.
		/// </summary>
		/// <param name="characterId">캐릭터 ID (1: HeeJae, 2: Player, 3: Player 1)</param>
		/// <returns>선택된 캐릭터 프리팹 또는 기본 프리팹</returns>
		private NetworkObject GetPlayerPrefabByCharacterId(int characterId)
		{
			// CharacterPrefabs 배열이 설정되어 있고 유효한 범위인지 확인
			if (CharacterPrefabs != null && characterId > 0 && characterId <= CharacterPrefabs.Length)
			{
				NetworkObject selectedPrefab = CharacterPrefabs[characterId - 1]; // ID는 1부터 시작하므로 인덱스는 0부터
				if (selectedPrefab != null)
				{
					Debug.Log($"[GameManager] 캐릭터 ID {characterId}에 해당하는 프리팹 선택: {selectedPrefab.name}");
					return selectedPrefab;
				}
				else
				{
					Debug.LogWarning($"[GameManager] 캐릭터 ID {characterId}에 해당하는 프리팹이 null입니다. 기본 프리팹을 사용합니다.");
				}
			}
			else
			{
				Debug.LogWarning($"[GameManager] CharacterPrefabs 배열이 설정되지 않았거나 유효하지 않은 캐릭터 ID: {characterId}. 기본 프리팹을 사용합니다.");
			}

			// 폴백: 기본 PlayerPrefab 사용
			return PlayerPrefab;
		}



		/// <summary>
		/// 씬 전환 후 기존 NetworkRunner 찾기 및 연결
		/// </summary>
		private void Start()
		{
			// 현재 씬이 로비인지 확인
			string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
			if (currentSceneName.Contains("Lobby") || currentSceneName.Contains("lobby"))
			{
				// 로비 씬에서는 GameManager 비활성화
				gameObject.SetActive(false);
				return;
			}

			// NetworkRunner 초기화 시작

			// 게임 시작 시 즉시 커서 잠금 (플레이어 입력 활성화)
			SetGameCursorState();

			// 모든 NetworkRunner 찾기
			var allRunners = FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None);
			// NetworkRunner 검색 완료

			// 🔥 핵심: 기존 NetworkRunner 우선 재사용
			var existingRunner = FindAnyObjectByType<NetworkRunner>();
			if (existingRunner != null)
			{
				// 기존 NetworkRunner 발견

				// DontDestroyOnLoad로 설정된 NetworkRunner인지 확인
				if (existingRunner.gameObject.scene.name != "DontDestroyOnLoad")
				{
					DontDestroyOnLoad(existingRunner);
				}

				// 기존 NetworkRunner 재사용 시도
				StartCoroutine(ReuseExistingNetworkRunner(existingRunner));
			}
			else
			{
				// NetworkRunner를 찾을 수 없음 - 새로운 NetworkRunner 생성
				StartCoroutine(CreateNewNetworkRunner());
			}
		}

		/// <summary>
		/// 기존 NetworkRunner 재사용 시도
		/// </summary>
		private System.Collections.IEnumerator ReuseExistingNetworkRunner(NetworkRunner runner)
		{
			// 기존 NetworkRunner 재사용 프로세스 시작

			// 최대 5초 동안 연결 상태 재확인
			float timeout = 5f;
			float elapsedTime = 0f;

			while (elapsedTime < timeout)
			{
				// NetworkRunner 유효성 확인
				if (runner == null || runner.gameObject == null)
				{
					Debug.LogError("[GameManager] ❌ NetworkRunner가 null이 됨 - 재사용 불가");
					yield break;
				}

				// NetworkRunner 상태 확인 (더 관대한 조건)
				if (runner.IsRunning)
				{
					// 기존 NetworkRunner가 실행 중 - Spawned() 콜백에서 스폰 처리
					// 플레이어 스폰은 Spawned() 콜백에서만 처리 (중복 방지)
					yield break;
				}

				// 잠시 대기 후 재확인
				elapsedTime += 0.2f;
				yield return new WaitForSeconds(0.2f);
			}

			// 타임아웃 발생 - NetworkRunner가 실행되지 않음
			// 기존 NetworkRunner 재사용 타임아웃 - 새 Runner 생성으로 진행
		}

		/// <summary>
		/// 새로운 NetworkRunner 생성 및 시작
		/// </summary>
		private System.Collections.IEnumerator CreateNewNetworkRunner()
		{
			// 중복 생성 방지
			if (isCreatingNewRunner)
			{
				// 이미 새로운 NetworkRunner를 생성 중 - 중복 요청 무시
				yield break;
			}
			
			isCreatingNewRunner = true;
			// 새로운 NetworkRunner 생성 시작

			// 잠시 대기 (연결 안정화)
			yield return new WaitForSeconds(1f);

			// 기존 NetworkRunner가 있다면 정리
			var existingRunner = FindAnyObjectByType<NetworkRunner>();
			if (existingRunner != null)
			{
				// 기존 NetworkRunner 정리 중
				if (existingRunner.IsRunning)
				{
					existingRunner.Shutdown();
				}
				Destroy(existingRunner.gameObject);
				yield return new WaitForSeconds(0.5f); // 정리 완료 대기
			}

			// GameDataManager에서 룸 정보 가져오기
			if (GameDataManager.Instance == null)
			{
				Debug.LogError("[GameManager] GameDataManager가 없어서 NetworkRunner를 생성할 수 없음");
				isCreatingNewRunner = false;
				yield break;
			}

			string roomName = GameDataManager.Instance.roomName;
			if (string.IsNullOrEmpty(roomName))
			{
				roomName = "Room_" + UnityEngine.Random.Range(1000, 9999);
				// 룸 이름 자동 생성
			}

			// 새로운 NetworkRunner 게임오브젝트 생성
			GameObject runnerGO = new GameObject("NetworkRunner_Game");
			DontDestroyOnLoad(runnerGO);

			NetworkRunner newRunner = runnerGO.AddComponent<NetworkRunner>();
			// 새로운 NetworkRunner 생성 완료

			// NetworkRunner 시작
			var startGameArgs = new StartGameArgs()
			{
				GameMode = GameMode.Shared,
				SessionName = roomName,
				PlayerCount = 2,
				SceneManager = null
			};

			Debug.Log($"[GameManager] 🚀 새로운 NetworkRunner 시작 중: {roomName}");

			Task<StartGameResult> result = null;
			result = newRunner.StartGame(startGameArgs);

			yield return new WaitUntil(() => result.IsCompleted);

			if (result.Result.Ok)
			{
				Debug.Log("[GameManager] ✅ 새로운 NetworkRunner 시작 성공!");

				// 시작 성공 시 충분한 시간 대기 후 플레이어 스폰 시도
				yield return new WaitForSeconds(3f);

				// 연결 상태 확인
				if (newRunner.IsRunning && newRunner.IsConnectedToServer)
				{
					Debug.Log("[GameManager] ✅ 새로운 NetworkRunner 연결 성공! Spawned() 콜백에서 스폰 처리됨");
					// 플레이어 스폰은 Spawned() 콜백에서만 처리 (중복 방지)
				}
				else
				{
					Debug.LogError($"[GameManager] ❌ 새로운 NetworkRunner 연결 상태 불량: IsRunning={newRunner.IsRunning}, IsConnected={newRunner.IsConnectedToServer}");
				}
			}
			else
			{
				Debug.LogError($"[GameManager] ❌ 새로운 NetworkRunner 시작 실패: {result.Result.ShutdownReason}");
				if (runnerGO != null)
				{
					Destroy(runnerGO);
				}
			}
			
			// 생성 완료 플래그 해제
			isCreatingNewRunner = false;
		}

		/// <summary>
		/// 지연 후 플레이어 스폰 시도
		/// </summary>
		private System.Collections.IEnumerator SpawnPlayerAfterDelay(NetworkRunner runner)
		{
			// 대기 시간을 여러 단계로 나누어 중간에 null 체크
			for (int i = 0; i < 20; i++) // 2초를 0.1초씩 20번으로 나눔
			{
				// 매번 NetworkRunner 유효성 확인
				if (runner == null)
				{
					Debug.LogWarning("[GameManager] ⚠️ 대기 중 NetworkRunner가 null이 됨 - 스폰 중단");
					yield break;
				}
				
				yield return new WaitForSeconds(0.1f);
			}

			// 최종 NetworkRunner 유효성 확인
			if (runner == null)
			{
				Debug.LogError("[GameManager] ❌ NetworkRunner가 null입니다!");
				yield break;
			}

			// NetworkRunner가 여전히 유효한지 확인
			if (runner.gameObject == null)
			{
				Debug.LogError("[GameManager] ❌ NetworkRunner GameObject가 null입니다!");
				yield break;
			}

			// CharacterPrefabs 배열 및 PlayerPrefab null 체크
			if (CharacterPrefabs == null || CharacterPrefabs.Length == 0)
			{
				Debug.LogWarning("[GameManager] CharacterPrefabs 배열이 설정되지 않음 - PlayerPrefab 사용");
				if (PlayerPrefab == null)
				{
					Debug.LogWarning("[GameManager] PlayerPrefab이 null - Resources에서 로드 시도");
					PlayerPrefab = Resources.Load<NetworkObject>("Player");

					if (PlayerPrefab == null)
					{
						Debug.LogError("[GameManager] ❌ PlayerPrefab을 찾을 수 없습니다! Resources/Player.prefab 확인 필요");
						yield break;
					}
					else
					{
						Debug.Log($"[GameManager] ✅ PlayerPrefab 자동 로드 성공: {PlayerPrefab.name}");
					}

				}
			}
			else
			{
				Debug.Log($"[GameManager] ✅ CharacterPrefabs 배열 설정됨: {CharacterPrefabs.Length}개 프리팹");
			}

			// NetworkRunner 상태 확인 (더 관대한 조건)
			if (!runner.IsRunning)
			{
				Debug.LogError($"[GameManager] ❌ NetworkRunner가 실행되지 않음: IsRunning={runner.IsRunning}");
				Debug.LogWarning("[GameManager] ⚠️ NetworkRunner 재시작 필요");
				yield break;
			}

			// 이미 스폰된 플레이어가 있는지 확인
			var existingPlayer = runner.GetPlayerObject(runner.LocalPlayer);
			if (existingPlayer != null)
			{
				Debug.Log("[GameManager] ✅ 이미 스폰된 플레이어 존재 - 기존 방에 정상 연결됨");
				SetGameCursorState();
				yield break;
			}

			// 안전한 스폰 위치 계산
			var pose = GetSpawnPoseForLocalPlayer();

			// 캐릭터 ID에 따른 프리팹 선택
			int characterId = GameDataManager.Instance != null ? GameDataManager.Instance.selectedCharacterId : 1;
			NetworkObject selectedPrefab = GetPlayerPrefabByCharacterId(characterId);


			// 기존 NetworkRunner로 플레이어 스폰 시도
			Debug.Log($"[GameManager] 캐릭터 ID {characterId}로 플레이어 스폰 시도: {selectedPrefab.name}");

			// 플레이어 스폰 시도
			var spawnedPlayer = runner.Spawn(selectedPrefab, pose.pos, pose.rot, runner.LocalPlayer);

			if (spawnedPlayer != null)
			{
				// 기존 방에서 플레이어 스폰 성공
				// 플레이어 스폰 후 커서 잠금 설정
				SetGameCursorState();
			}
			else
			{
				Debug.LogError("[GameManager] ❌ 플레이어 스폰 실패 - spawnedPlayer가 null입니다");
			}
		}

		public override void Spawned()
		{
			// 게임 세션 정보 로그
			Debug.Log($"[GameManager] 게임 세션 시작 - 모드: {Runner.GameMode}, 세션: {Runner.SessionInfo?.Name}");

			// NetworkRunner 콜백 등록
			Runner.AddCallbacks(this);

			// NetworkRunner가 실행된 후 Vivox 초기화
			if (initializeVivoxOnStart)
			{
				EnsureVivoxPTTBootstrap();
			}

			// 복잡한 채팅 시스템 비활성화 옵션
			if (!disableComplexChatSystems && Runner.GameMode == GameMode.Host)
			{
				SpawnNetworkChatManager();
			}
			else if (useSimplePTTOnly)
			{
				Debug.Log("[GameManager] 간단한 PTT 전용 모드 - 복잡한 채팅 시스템 비활성화");
			}

			// 안전한 플레이어 스폰 (지연 후 시도)
			StartCoroutine(SpawnPlayerSafely());
		}

		// 스폰 슬롯 계산 용 헬퍼 추가 
        private int GetSlot() => (Runner != null) ? NetworkJoinUtil.GetStableJoinIndex(Runner) : 0;
        private (Vector3 pos, Quaternion rot) GetSpawnPoseForLocalPlayer()
        {
            var sp = GetSpawnPoints();
            float rad, hgt;

            // 선택한 캐릭터 프리팹 결정
            int characterId = GameDataManager.Instance != null ? GameDataManager.Instance.selectedCharacterId : 1;
            if (CharacterPrefabs != null && CharacterPrefabs.Length > 0)
                characterId = Mathf.Clamp(characterId, 1, CharacterPrefabs.Length);
            var selectedPrefab = GetPlayerPrefabByCharacterId(characterId);

            if (sp != null && TryGetCapsuleFromPrefab(selectedPrefab, out rad, out hgt))
            {
                var mask = BuildAutoMask();
                int mySlot = GetSlot();
                int other = mySlot ^ 1;

                bool myBusy = sp.IsOccupied(mySlot, rad, hgt, mask);
                bool otherBusy = sp.IsOccupied(other, rad, hgt, mask);

                // 1) 내 자리 우선, 바쁘면 다른 슬롯
                int chosen = (!myBusy) ? mySlot : (!otherBusy ? other : mySlot);

                // 2) 선택 슬롯의 '안전 포즈' 우선 사용
                if (sp.TryGetSafePose(chosen, rad, hgt, mask, out var pose))
                {
                    // 3) 둘 다 바쁠 때는 각자 반대 방향으로 살짝 밀기(결정론)
                    if (myBusy && otherBusy)
                    {
                        float dir = (mySlot == 0) ? +1f : -1f; // A는 +X, B는 -X
                        pose.position += new Vector3(0.6f * dir, 0f, 0f);
                    }
                    return (pose.position, pose.rotation);
                }
            }

            // 폴백: 기존 랜덤
            return (GetSafeSpawnPosition(), Quaternion.identity);
        }






        /// <summary>
        /// 안전하게 플레이어를 스폰하는 코루틴
        /// </summary>
        private System.Collections.IEnumerator SpawnPlayerSafely()
		{
			Debug.Log("[GameMnager] Spawned()에서 플레이어 스폰 대기 중...");

			// NetworkRunner가 완전히 준비될 때까지 대기
			yield return new WaitForSeconds(1f);

			// CharacterPrefabs 배열 및 PlayerPrefab null 체크
			if (CharacterPrefabs == null || CharacterPrefabs.Length == 0)
			{
				Debug.LogWarning("[GameManager] Spawned()에서 CharacterPrefabs 배열이 설정되지 않음 - PlayerPrefab 사용");
				if (PlayerPrefab == null)
				{
					Debug.LogWarning("[GameManager] Spawned()에서 PlayerPrefab이 null - Resources에서 로드 시도");
					PlayerPrefab = Resources.Load<NetworkObject>("Player");

					if (PlayerPrefab == null)
					{
						Debug.LogError("[GameManager] ❌ Spawned()에서 PlayerPrefab을 찾을 수 없습니다!");
						yield break;
					}
					else
					{
						Debug.Log($"[GameManager] ✅ Spawned()에서 PlayerPrefab 자동 로드 성공: {PlayerPrefab.name}");
					}
				}
			}
			else
			{
				Debug.Log($"[GameManager] ✅ Spawned()에서 CharacterPrefabs 배열 설정됨: {CharacterPrefabs.Length}개 프리팹");
			}

			// 이미 스폰된 플레이어가 있는지 확인
			var existingPlayer = Runner.GetPlayerObject(Runner.LocalPlayer);
			if (existingPlayer != null)
			{
				Debug.Log("[GameManager] ✅ Spawned()에서 이미 스폰된 플레이어 존재 - 기존 방에 정상 연결됨");
				SetGameCursorState();
				yield break;
			}

			// 안전한 스폰 위치 계산
			var pose = GetSpawnPoseForLocalPlayer();

			// 캐릭터 ID에 따른 프리팹 선택
			int characterId = GameDataManager.Instance != null ? GameDataManager.Instance.selectedCharacterId : 1;
			NetworkObject selectedPrefab = GetPlayerPrefabByCharacterId(characterId);

			Debug.Log($"[GameManager] Spawned()에서 플레이어 스폰 시도: {pose.pos} rotY:{pose.rot.eulerAngles.y:F1}");
			Debug.Log($"[GameManager] 선택된 프리팹: {selectedPrefab.name} (캐릭터 ID: {characterId})");
			Debug.Log($"[GameManager] NetworkRunner 세션: {Runner.SessionInfo?.Name}");


			// 플레이어 스폰 시도
			var spawnedPlayer = Runner.Spawn(selectedPrefab, pose.pos, pose.rot, Runner.LocalPlayer);

			if (spawnedPlayer != null)
			{
				Debug.Log("[GameManager] ✅ Spawned()에서 플레이어 스폰 성공");

				// 플레이어 스폰 후 커서 잠금 설정
				SetGameCursorState();
			}
			else
			{
				Debug.LogError("[GameManager] ❌ Spawned()에서 플레이어 스폰 실패 - spawnedPlayer가 null입니다");
			}
		}

		private SpawnPoints GetSpawnPoints()
		{
			if (spawnPointsContainer != null)
			{
				var sp = spawnPointsContainer.GetComponent<SpawnPoints>();
				if (sp != null) return sp;
			}
			// 컨테이너가 비었거나 컴포넌트가 없으면 씬에서 직접 탐색
			return FindAnyObjectByType<SpawnPoints>();
		}

		private void SpawnNetworkChatManager()
		{
			// 복잡한 채팅 시스템이 필요한 경우에만 실행
			if (NetworkChatPrefab != null)
			{
				var networkChatObject = Runner.Spawn(NetworkChatPrefab);
				Debug.Log("[GameManager] NetworkChatManager 네트워크 스폰 완료");
			}
			else
			{
				Debug.LogWarning("[GameManager] NetworkChatPrefab이 설정되지 않음");
			}
		}

		private void EnsureVivoxPTTBootstrap()
		{
			if (FindFirstObjectByType<VivoxPTTBootstrap>() != null)
			{
				Debug.Log("[GameManager] VivoxPTTBootstrap already exists");
				return;
			}

			var go = new GameObject("VivoxPTTBootstrap");
			go.AddComponent<VivoxPTTBootstrap>();
			Debug.Log("[GameManager] VivoxPTTBootstrap created - Simple PTT ready");
		}

		/// <summary>
		/// 플레이어 연결 시 호출 (Fusion 이벤트)
		/// </summary>
		public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
		{
			connectedPlayerCount++;
			Debug.Log($"[GameManager] 플레이어 연결: {player} (총 {connectedPlayerCount}명)");

			// 2명 제한 검사
			if (enforcePlayerLimit && connectedPlayerCount > GameConstants.MAX_PLAYERS_PER_GAME)
			{
				Debug.LogWarning($"[GameManager] 최대 플레이어 수 초과! {player} 연결 해제");

				// 3번째 플레이어 즉시 차단
				if (Object.HasStateAuthority)
				{
					Runner.Disconnect(player);
					connectedPlayerCount--; // 카운트 되돌리기
				}
			}
			else
			{
				if (connectedPlayerCount >= 2)
				{
					LoadingOverlay.Hide();
					if (_winByDefaultCoroutine != null)
					{
						StopCoroutine(_winByDefaultCoroutine);
						_winByDefaultCoroutine = null;
						Debug.Log("[GameManager] 🚫 부전승 타이머 취소 (상대 재접속)");
					}
				}
				else
				{
					LoadingOverlay.SetMessage("상대 입장 대기 중…");
				}
				Debug.Log($"[GameManager] ✅ 플레이어 {player} 연결 허용 ({connectedPlayerCount}/{GameConstants.MAX_PLAYERS_PER_GAME})");
			}
		}

		/// <summary>
		/// 플레이어 연결 해제 시 호출 (Fusion 이벤트)
		/// </summary>
		public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
		{
			connectedPlayerCount = Mathf.Max(0, connectedPlayerCount - 1);
			Debug.Log($"[GameManager] 플레이어 연결 해제: {player} (총 {connectedPlayerCount}명)");

			// 결과 패널이 활성화된 경우 로딩 오버레이를 표시하지 않음
			if (UIManager.Instance != null && UIManager.Instance.IsResultPanelActive)
			{
				return;
			}

			// 1명 남았을 때 대기 상태로 전환 가능
			if (connectedPlayerCount == 1)
			{
				LoadingOverlay.Show("상대방 대기 중...");
				Debug.Log("[GameManager] 🔄 상대방 대기 중... (1/2)");
				_winByDefaultCoroutine = StartCoroutine(WaitForOpponentTimeout());
			}
			else if (connectedPlayerCount == 0)
			{
				Debug.Log("[GameManager] 📭 모든 플레이어 연결 해제");
			}
		}

		/// <summary>
		/// ✨ (추가) 8초 동안 상대방을 기다리는 코루틴
		/// </summary>
		private IEnumerator WaitForOpponentTimeout()
		{
			Debug.Log("[GameManager] ⏱️ 8초 부전승 타이머를 시작합니다.");

			// 8초 대기
			yield return new WaitForSeconds(8f);

			if (connectedPlayerCount == 1)
			{
				Debug.Log("[GameManager] 🏆 8초 경과. 상대방이 접속하지 않아 부전승으로 처리합니다.");

				// 승리 패널 활성화 (API 호출은 VictoryResultText가 담당)
				if (UIManager.Instance != null)
				{
					// DuelManager의 Rpc_EndGame을 호출하는 것이 더 안정적일 수 있습니다.
					// 여기서는 간단하게 UIManager를 직접 호출합니다.
					UIManager.Instance.ShowResultPanel(true); // true는 승리를 의미

					// 커서 잠금 해제 및 보이기
					Cursor.lockState = CursorLockMode.None;
					Cursor.visible = true;
				}
				else
				{
					Debug.LogError("[GameManager] UIManager 참조가 없습니다! 승리 패널을 활성화할 수 없습니다.");
				}
			}
			else
			{
				Debug.Log("[GameManager] ⏸️ 8초가 지나기 전에 상대방이 접속하여 부전승 처리를 취소합니다.");
			}

			// 코루틴 종료 후 변수 초기화
			_winByDefaultCoroutine = null;
		}

		/// <summary>
		/// 현재 연결된 플레이어 수 확인 (디버그용)
		/// </summary>
		[ContextMenu("Show Connected Players")]
		public void ShowConnectedPlayers()
		{
			Debug.Log($"=== GameManager 상태 ===");
			Debug.Log($"연결된 플레이어: {connectedPlayerCount}/{GameConstants.MAX_PLAYERS_PER_GAME}");
			Debug.Log($"플레이어 제한 활성화: {enforcePlayerLimit}");
			Debug.Log($"Host 권한: {Object.HasStateAuthority}");
		}

		// INetworkRunnerCallbacks 필수 메서드들 (빈 구현)
		public void OnConnectedToServer(NetworkRunner runner) { }
		public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
		public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
		public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
		public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) 
		{
			Debug.Log($"🔌 서버 연결 해제: {reason}");
			
			// 연결 해제 시 플레이어 수 초기화
			connectedPlayerCount = 0;
			
			// 서버 로직 오류 (Code: 104) 등 특정 이유로 연결이 끊어진 경우 자동 복구 시도
			if (reason == NetDisconnectReason.Unknown || reason == NetDisconnectReason.Timeout)
			{
				Debug.LogWarning($"[GameManager] ⚠️ 서버에서 연결 해제됨: {reason} - 자동 재연결 시도");
				StartCoroutine(CreateNewNetworkRunner());
			}
			else
			{
				Debug.LogWarning($"[GameManager] ⚠️ 서버에서 연결 해제됨: {reason} - 수동으로 재연결 필요");
			}
		}
		public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
		public void OnInput(NetworkRunner runner, NetworkInput input) { }
		public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
		public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
		public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
		public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
		public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, System.ArraySegment<byte> data) { }
		public void OnSceneLoadDone(NetworkRunner runner) { }
		public void OnSceneLoadStart(NetworkRunner runner) { }
		public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
		public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) 
		{
			Debug.Log($"🔌 NetworkRunner 종료: {shutdownReason}");
			
			// 연결 해제 시 플레이어 수 초기화
			connectedPlayerCount = 0;
			
			// 특정 종료 이유에 대해서만 자동 복구 시도
			if (shutdownReason == ShutdownReason.Error || shutdownReason == ShutdownReason.IncompatibleConfiguration)
			{
				Debug.LogWarning($"[GameManager] ⚠️ NetworkRunner 종료됨: {shutdownReason} - 자동 재연결 시도");
				StartCoroutine(CreateNewNetworkRunner());
			}
			else
			{
				Debug.LogWarning($"[GameManager] ⚠️ NetworkRunner 종료됨: {shutdownReason} - 수동으로 재연결 필요");
			}
		}
		public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }

		/// <summary>
		/// 안전한 스폰 위치 계산 (기존 03Game 로직 복원)
		/// </summary>
		private Vector3 GetSafeSpawnPosition()
		{
			var randomPositionOffset = Random.insideUnitCircle * SpawnRadius;
			var basePosition = transform.position;

			Debug.Log($"[GameManager] 📍 GameManager 기준 위치: {basePosition}");

			// 기존 03Game 로직: GameManager transform 위치를 기준으로 스폰
			var spawnPosition = basePosition + new Vector3(randomPositionOffset.x, 0f, randomPositionOffset.y);

			Debug.Log($"[GameManager] ✅ 계산된 스폰 위치: {spawnPosition}");
			Debug.Log($"[GameManager] 📏 랜덤 오프셋: ({randomPositionOffset.x:F2}, {randomPositionOffset.y:F2}) | 반경: {SpawnRadius}");

			return spawnPosition;
		}

		/// <summary>
		/// 게임 플레이용 커서 상태 설정 (게임 씬에서만 적용)
		/// </summary>
		private void SetGameCursorState()
		{
			// 일단 무조건 커서 잠금 (디버깅용)
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
			Debug.Log($"[GameManager] ✅ 강제 커서 잠금 설정 완료 - LockState: {Cursor.lockState}");
		}

        // PlayerPrefab에서 KCC/CharacterController/CapsuleCollider 순으로 캡슐 정보를 읽음
        private bool TryGetCapsuleFromPrefab(NetworkObject prefab, out float radius, out float height)
        {
            radius = 0.3f; height = 1.8f;
            if (prefab == null) return false;

            var kcc = prefab.GetComponentInChildren<SimpleKCC>(true);
            if (kcc != null && TryReadKCCCapsule(kcc, out radius, out height)) { ApplyScale(kcc.transform, ref radius, ref height); return true; }

            if (prefab.TryGetComponent<CharacterController>(out var cc)) { radius = cc.radius; height = cc.height; ApplyScale(cc.transform, ref radius, ref height); return true; }
            var ccChild = prefab.GetComponentInChildren<CharacterController>(true);
            if (ccChild != null) { radius = ccChild.radius; height = ccChild.height; ApplyScale(ccChild.transform, ref radius, ref height); return true; }

            if (prefab.TryGetComponent<CapsuleCollider>(out var cap)) { ExtractFromCapsuleCollider(cap, out radius, out height); return true; }
            var capChild = prefab.GetComponentInChildren<CapsuleCollider>(true);
            if (capChild != null) { ExtractFromCapsuleCollider(capChild, out radius, out height); return true; }

            return true; // 못 찾으면 기본값 유지
        }


        private bool TryReadKCCCapsule(SimpleKCC kcc, out float radius, out float height)
		{
			radius = 0.3f; height = 1.8f;
			var t = kcc.GetType();
			const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

			// 버전별 명칭 대응
			float? r = (t.GetProperty("CapsuleRadius", F)?.GetValue(kcc) as float?) ??
					(t.GetProperty("Radius",        F)?.GetValue(kcc) as float?) ??
					(t.GetField   ("CapsuleRadius", F)?.GetValue(kcc) as float?) ??
					(t.GetField   ("Radius",        F)?.GetValue(kcc) as float?);

			float? h = (t.GetProperty("CapsuleHeight", F)?.GetValue(kcc) as float?) ??
					(t.GetProperty("Height",        F)?.GetValue(kcc) as float?) ??
					(t.GetField   ("CapsuleHeight", F)?.GetValue(kcc) as float?) ??
					(t.GetField   ("Height",        F)?.GetValue(kcc) as float?);

			if (r.HasValue && h.HasValue)
			{
				radius = Mathf.Max(0.01f, r.Value);
				height = Mathf.Max(0.02f, h.Value);
				return true;
			}
			return false;
		}

		private LayerMask BuildAutoMask()
		{
			return ~0; // 기본적으로 모든 레이어 포함
		}

		// --- 콜라이더/스케일 보정 유틸 (필요 최소만) ---
		private void ApplyScale(Transform tr, ref float radius, ref float height)
		{
			var s = tr.lossyScale;
			float horiz = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
			float vert  = Mathf.Abs(s.y);
			radius *= horiz;
			height *= vert;
			height = Mathf.Max(height, radius * 2f + 0.01f);
		}
		private void ExtractFromCapsuleCollider(CapsuleCollider cap, out float radius, out float height)
		{
			radius = cap.radius; height = cap.height;
			var s = cap.transform.lossyScale;
			switch (cap.direction)
			{
				case 0: radius *= Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)); height *= Mathf.Abs(s.x); break; // X축
				case 1: radius *= Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)); height *= Mathf.Abs(s.y); break; // Y축(일반적)
				case 2: radius *= Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)); height *= Mathf.Abs(s.z); break; // Z축
			}
			height = Mathf.Max(height, radius * 2f + 0.01f);
		}


		private void OnDestroy()
		{
			// 콜백 해제
			if (Runner != null)
			{
				Runner.RemoveCallbacks(this);
			}
		}
	}
}