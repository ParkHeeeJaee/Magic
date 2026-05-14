using UnityEngine;

[CreateAssetMenu(fileName = "ApiConfig", menuName = "Configuration/API Configuration")]
public class ApiConfig : ScriptableObject
{
    [Header("API Base URL")]
    [Tooltip("API 서버의 기본 URL (예: https://j13e204.p.ssafy.io)")]
    public string apiBaseUrl = "https://j13e204.p.ssafy.io";

    [Header("Endpoints")]
    [Tooltip("회원가입 엔드포인트 (예: /api/user/register)")]
    public string signupEndpoint = "/api/user/register";

    [Tooltip("로그인 엔드포인트 (예: /api/user/login)")]
    public string loginEndpoint = "/api/user/login";

    [Tooltip("캐릭터 정보 업데이트 엔드포인트 (예: /api/user/character)")]
    public string characterEndpoint = "/api/user/character";

    [Tooltip("사용자 정보 업데이트 엔드포인트 (예: /api/user)")]
    public string userUpdateEndpoint = "/api/user";
}
