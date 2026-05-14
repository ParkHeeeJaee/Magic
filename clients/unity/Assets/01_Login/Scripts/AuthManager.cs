using UnityEngine;

public class AuthManager : MonoBehaviour
{
    // 정적 인스턴스 변수
    public static AuthManager Instance { get; private set; }

    // 토큰을 저장할 비공개 변수
    private string _accessToken;
    private string _refreshToken;

    // 다른 스크립트에서 토큰을 가져올 수 있는 공개 속성
    public string AccessToken => _accessToken;
    public string RefreshToken => _refreshToken;
    public bool IsAuthenticated => !string.IsNullOrEmpty(_accessToken);

    private void Awake()
    {
        // 싱글톤 패턴 구현
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 씬이 바뀌어도 파괴되지 않게 설정
        }
        else
        {
            Destroy(gameObject); // 이미 인스턴스가 존재하면 현재 오브젝트 파괴
        }

        // 게임 시작 시 토큰 로드
        LoadTokensOnStart();
    }

    private void LoadTokensOnStart()
    {
        // TokenManager에서 저장된 토큰을 불러옵니다.
        var tokens = TokenManager.LoadTokens();

        // 불러온 토큰이 유효한지 확인
        if (!string.IsNullOrEmpty(tokens.accessToken) && !string.IsNullOrEmpty(tokens.refreshToken))
        {
            // 메모리에 토큰 저장
            _accessToken = tokens.accessToken;
            _refreshToken = tokens.refreshToken;
            Debug.Log("이전에 저장된 토큰을 성공적으로 로드했습니다.");
        }
        else
        {
            Debug.Log("저장된 토큰이 없거나 유효하지 않습니다.");
        }
    }

    // 로그인 성공 시 호출하여 토큰을 메모리에 저장하고 파일에 저장하는 메서드
    public void SetTokens(string accessToken, string refreshToken)
    {
        _accessToken = accessToken;
        _refreshToken = refreshToken;
        TokenManager.SaveTokens(accessToken, refreshToken);
        Debug.Log("새로운 토큰이 메모리와 파일에 저장되었습니다.");
    }
    
    // 로그아웃 시 토큰 제거
    public void ClearTokens()
    {
        _accessToken = null;
        _refreshToken = null;
        TokenManager.SaveTokens(null, null); // 파일에서 토큰 정보 삭제
        Debug.Log("토큰 정보가 삭제되었습니다.");
    }
}