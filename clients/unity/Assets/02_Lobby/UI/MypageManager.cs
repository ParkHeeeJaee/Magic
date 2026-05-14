using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;
using Newtonsoft.Json;
using System; // DateTime 사용을 위해 추가

public class MypageManager : MonoBehaviour
{
    [Header("설정")]
    [Tooltip("API 엔드포인트 설정이 담긴 ScriptableObject")]
    [SerializeField] private ApiConfig apiConfig;
    private string _matchHistoryApiUrl;

    [Header("UI 요소")]
    [Tooltip("대전 기록 아이템이 생성될 부모 객체 (Content 등)")]
    [SerializeField] private Transform matchHistoryContainer;
    [Tooltip("대전 기록 하나를 표시할 UI 프리팹")]
    [SerializeField] private GameObject matchHistoryItemPrefab;

    [Tooltip("유저 닉네임 텍스트")]
    public TMP_Text userNicknameText;
    
    [Header("승률 표시 UI")]
    [Tooltip("승률 정보를 표시할 텍스트 (00전 00승 00패 승률 45% 형식)")]
    public TMP_Text matchRecordText;

    #region 데이터 구조 정의
    // 서버 응답의 최상위 구조
    [System.Serializable]
    private class MatchHistoryResponse
    {
        public bool success;
        public string message;
        public List<MatchData> matches;
    }

    // 개별 대전 기록 데이터
    [System.Serializable]
    public class MatchData // MatchHistoryItemUI에서 참조할 수 있도록 public으로 변경
    {
        public int id;
        public int userId;
        public string userNickname;
        public string result;
        public string createdAt;
    }
    #endregion

    private void Awake()
    {
        if (apiConfig == null)
        {
            // ApiConfig가 할당되지 않은 경우 Resources 폴더에서 로드 시도
            apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        }

        if (apiConfig != null)
        {
            _matchHistoryApiUrl = apiConfig.apiBaseUrl + "/api/Match/history";
            Debug.Log($"✅ Match History API URL 설정 완료: {_matchHistoryApiUrl}");
        }
        else
        {
            Debug.LogError("❌ ApiConfig를 찾을 수 없습니다. API 요청이 불가능합니다.");
        }
    }

    // MypagePanel이 활성화될 때마다 호출됩니다.
    private void OnEnable()
    {
        // 닉네임 UI 업데이트
        if (userNicknameText != null && GameDataManager.Instance != null)
        {
            userNicknameText.text = GameDataManager.Instance.playerNickname;
        }

        // 승률 정보 업데이트
        UpdateMatchRecordInfo();

        // 대전 기록을 불러오는 코루틴 시작
        StartCoroutine(GetMatchHistoryCoroutine());
    }

    // MypagePanel이 비활성화될 때 호출됩니다.
    private void OnDisable()
    {
        // 패널이 닫힐 때 실행 중인 모든 코루틴을 중지합니다.
        // 이렇게 하면 비동기 작업(API 요청 등)이 완료된 후,
        // 이미 파괴된 UI 객체에 접근하려는 것을 방지할 수 있습니다.
        StopAllCoroutines();
        Debug.Log("MypageManager 비활성화: 모든 코루틴 중지");
    }

    /// <summary>
    /// 서버로부터 대전 기록을 GET 요청으로 받아오는 코루틴
    /// </summary>
    private IEnumerator GetMatchHistoryCoroutine()
    {
        // UI를 초기화하여 중복 표시 방지
        ClearHistoryUI();

        // API URL 또는 프리팹이 설정되지 않았다면 실행 중지
        if (string.IsNullOrEmpty(_matchHistoryApiUrl) || matchHistoryItemPrefab == null)
        {
            // ⭐️ 문제의 원인을 정확히 파악하기 위한 상세 로그 추가
            if (string.IsNullOrEmpty(_matchHistoryApiUrl))
            {
                Debug.LogError("❌ [MypageManager] API URL이 설정되지 않았습니다. ApiConfig가 올바르게 로드되었는지, apiBaseUrl 필드가 채워져 있는지 확인해주세요.");
            }
            if (matchHistoryItemPrefab == null)
            {
                Debug.LogError("❌ [MypageManager] Match History Item Prefab이 할당되지 않았습니다. MypageManager 컴포넌트의 인스펙터 창에서 프리팹을 연결해주세요.");
            }
            yield break;
        }

        // 인증을 위한 액세스 토큰 가져오기
        string accessToken = AuthManager.Instance?.AccessToken;
        if (string.IsNullOrEmpty(accessToken))
        {
            Debug.LogError("❌ 액세스 토큰이 없습니다. 로그인 상태를 확인해주세요.");
            // 로그인 씬으로 보내거나, 에러 메시지 UI를 띄우는 등의 처리가 필요할 수 있습니다.
            yield break;
        }

        using (UnityWebRequest www = UnityWebRequest.Get(_matchHistoryApiUrl))
        {
            // 헤더에 액세스 토큰 추가
            www.SetRequestHeader("Authorization", "Bearer " + accessToken);

            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                // 요청 성공
                string jsonResponse = www.downloadHandler.text;
                Debug.Log($"✅ 대전 기록 수신 성공: {jsonResponse}");

                // JSON 데이터를 C# 객체로 파싱 (역직렬화)
                MatchHistoryResponse response = JsonConvert.DeserializeObject<MatchHistoryResponse>(jsonResponse);

                if (response != null && response.success)
                {
                    // 파싱 성공 및 API 응답 성공
                    PopulateHistoryUI(response.matches);
                }
                else
                {
                    Debug.LogWarning($"⚠️ 대전 기록 조회는 성공했으나, 서버에서 실패를 반환했습니다: {response?.message}");
                }
            }
            else
            {
                // 요청 실패
                Debug.LogError($"❌ 대전 기록 조회 실패: {www.error}");
                Debug.LogError($"응답 코드: {www.responseCode}");
            }
        }
    }

    /// <summary>
    /// 받아온 대전 기록 데이터로 UI를 채웁니다.
    /// </summary>
    /// <param name="matches">서버에서 받은 대전 기록 리스트</param>
    private void PopulateHistoryUI(List<MatchData> matches)
    {
        if (matches == null || matches.Count == 0)
        {
            Debug.Log("ℹ️ 표시할 대전 기록이 없습니다.");
            // TODO: "대전 기록이 없습니다" 라는 텍스트 UI를 띄워주면 더 좋습니다.
            return;
        }
        
        // id를 기준으로 내림차순 정렬 (최신 기록이 위로 오도록)
        matches.Sort((a, b) => b.id.CompareTo(a.id));

        for (int i = 0; i < matches.Count; i++)
        {
            MatchData match = matches[i];
            // 프리팹으로부터 UI 아이템 인스턴스 생성            
            GameObject itemGO = Instantiate(matchHistoryItemPrefab, matchHistoryContainer);

            // ⭐️ 더 이상 Find를 사용하지 않습니다.
            // 대신, 복제된 객체에서 MatchHistoryItemUI 컴포넌트를 가져옵니다.
            MatchHistoryItemUI itemUI = itemGO.GetComponent<MatchHistoryItemUI>();
            
            if (itemUI != null)
            {
                // 가져온 컴포넌트의 Setup 함수를 호출하여 데이터를 통째로 넘겨줍니다.
                itemUI.Setup(match, i, matches.Count);
            }
            else
            {
                Debug.LogError($"❌ '{matchHistoryItemPrefab.name}' 프리팹에 MatchHistoryItemUI 스크립트가 없습니다!");
            }
        }
    }

    /// <summary>
    /// 기존에 표시되던 대전 기록 UI를 모두 삭제합니다.
    /// </summary>
    private void ClearHistoryUI()
    {
        foreach (Transform child in matchHistoryContainer)
        {
            Destroy(child.gameObject);
        }
    }

    /// <summary>
    /// GameDataManager의 솔로 승/패 데이터를 사용하여 승률 정보를 계산하고 UI에 표시합니다.
    /// </summary>
    private void UpdateMatchRecordInfo()
    {
        if (GameDataManager.Instance == null)
        {
            Debug.LogWarning("⚠️ GameDataManager가 없어서 승률 정보를 업데이트할 수 없습니다!");
            return;
        }

        if (matchRecordText == null)
        {
            Debug.LogWarning("⚠️ matchRecordText가 할당되지 않았습니다!");
            return;
        }

        // GameDataManager에서 솔로 승/패 데이터 가져오기
        int soloWins = GameDataManager.Instance.soloWins;
        int soloLosses = GameDataManager.Instance.soloLosses;
        int totalMatches = soloWins + soloLosses;

        // 승률 계산 (0으로 나누기 방지)
        float winRate = totalMatches > 0 ? (float)soloWins / totalMatches * 100f : 0f;

        // 텍스트 포맷팅 (00전, 00승 00패, 승률 45% 형식)
        string matchRecordInfo = $"{totalMatches:D2}전\n{soloWins:D2}승  {soloLosses:D2}패\n승률 {winRate:F0}%";

        // UI에 표시
        matchRecordText.text = matchRecordInfo;

        Debug.Log($"✅ 승률 정보 업데이트: {totalMatches}전 {soloWins}승 {soloLosses}패 (승률: {winRate:F1}%)");
    }
}