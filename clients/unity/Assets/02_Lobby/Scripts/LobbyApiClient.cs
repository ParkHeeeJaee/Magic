using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

/// <summary>
/// 로비 씬에서 인증이 필요한 API를 호출하는 클라이언트
/// </summary>
public class LobbyApiClient : MonoBehaviour
{
    // 프로필 API 엔드포인트
    private const string PROFILE_API_URL = "https://your-api-domain.com/api/user/profile";
    
    // 랭킹 API 엔드포인트 (예시)
    private const string RANKING_API_URL = "https://your-api-domain.com/api/ranking";
    
    void Start()
    {
        // 로비 씬에 진입했을 때 사용자 프로필 정보를 자동으로 가져오는 예시
        FetchUserProfile();
    }
    
    /// <summary>
    /// 사용자 프로필 정보를 가져오는 메서드
    /// </summary>
    public void FetchUserProfile()
    {
        StartCoroutine(SendAuthenticatedRequest(PROFILE_API_URL, OnProfileFetchCompleted));
    }
    
    /// <summary>
    /// 랭킹 정보를 가져오는 메서드
    /// </summary>
    public void FetchRankingData()
    {
        StartCoroutine(SendAuthenticatedRequest(RANKING_API_URL, OnRankingFetchCompleted));
    }

    /// <summary>
    /// Authorization 헤더가 포함된 인증된 GET 요청을 보내는 코루틴
    /// </summary>
    /// <param name="url">요청을 보낼 API URL</param>
    /// <param name="callback">요청 완료 후 호출될 콜백 함수</param>
    private IEnumerator SendAuthenticatedRequest(string url, System.Action<string> callback)
    {
        // 1. AuthManager에서 액세스 토큰 가져오기
        string accessToken = AuthManager.Instance.AccessToken;

        if (string.IsNullOrEmpty(accessToken))
        {
            Debug.LogError("엑세스 토큰이 없습니다. 로그인 상태를 확인하세요.");
            // 토큰 없음 - 로그인 재시도 필요
            yield break;
        }

        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            // 2. 요청 헤더에 Authorization 필드 추가
            www.SetRequestHeader("Authorization", "Bearer " + accessToken);

            // 3. 요청 전송 및 응답 대기
            yield return www.SendWebRequest();

            // 4. 응답 결과 처리
            if (www.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ API 요청 성공: {url}");
                callback?.Invoke(www.downloadHandler.text);
            }
            else
            {
                Debug.LogError($"❌ API 요청 실패: {www.url}, 에러: {www.error}");
                // 토큰 만료 등 오류 처리
                callback?.Invoke(null);
            }
        }
    }
    
    /// <summary>
    /// 프로필 요청 완료 시 호출될 콜백 함수
    /// </summary>
    /// <param name="jsonResponse">API 응답 JSON</param>
    private void OnProfileFetchCompleted(string jsonResponse)
    {
        if (jsonResponse != null)
        {
            Debug.Log($"프로필 데이터 수신: {jsonResponse}");
            // JSON 데이터 파싱 및 UI 표시는 호출하는 쪽에서 처리
        }
    }
    
    /// <summary>
    /// 랭킹 요청 완료 시 호출될 콜백 함수
    /// </summary>
    /// <param name="jsonResponse">API 응답 JSON</param>
    private void OnRankingFetchCompleted(string jsonResponse)
    {
        if (jsonResponse != null)
        {
            Debug.Log($"랭킹 데이터 수신: {jsonResponse}");
            // JSON 데이터 파싱 및 UI 표시는 호출하는 쪽에서 처리
        }
    }
}