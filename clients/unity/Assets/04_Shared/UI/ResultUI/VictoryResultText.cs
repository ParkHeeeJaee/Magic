// VictoryResultText.cs
using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Networking;
using System.Text;
using Newtonsoft.Json;

[RequireComponent(typeof(TextMeshProUGUI))]
public class VictoryResultText : MonoBehaviour
{
    [Header("📜 승리 대사 목록")]
    [Tooltip("승리했을 때 표시될 오글거리는 대사 목록입니다.")]
    public List<string> victoryTexts = new List<string>
    {
        "흥, 승부는 나의 첫 주문이 완성되었을 때 이미 정해져 있었다.",
        "이것이... 나와 너의 '격'의 차이다.",
        "별들의 속삭임이... 결국 나의 승리를 예견하고 있었지.",
        "어라...? 이겨버렸네. 미안, 방금 시전한 주문의 여운에 심취해서 몰랐군.",
        "내 마력 앞에 무릎 꿇는 것, 그것이 너의 운명.",
        "그대의 마법은 화려했지만... '진짜'는 아니었군.",
        "최고의 마법사는... 승리마저도 일상으로 만든다네.",
        "나의 승리 화면을 보게 된 것을 영광으로 알도록."
    };

    [Header("타이핑 효과 설정")]
    [Tooltip("한 글자가 나타나는 시간 간격입니다.")]
    public float typingSpeed = 0.05f;

    [Header("API 설정")]
    [Tooltip("API 엔드포인트 설정이 담긴 ScriptableObject")]
    [SerializeField] private ApiConfig apiConfig;

    [Header("Scene 참조")]
    [Tooltip("결과 화면 종료 후 로비로 돌아가기 위한 SettingCanvas 참조")]
    public SettingCanvas settingCanvas;
    private string _matchSaveApiUrl;

    private TextMeshProUGUI textComponent;
    private Coroutine typingCoroutine;

    void Awake()
    {
        textComponent = GetComponent<TextMeshProUGUI>();

        if (apiConfig == null)
        {
            apiConfig = Resources.Load<ApiConfig>("ApiConfig");
        }

        if (apiConfig != null)
        {
            _matchSaveApiUrl = apiConfig.apiBaseUrl + "/api/Match/save";
            Debug.Log($"✅ Match Save API URL 설정 완료: {_matchSaveApiUrl}");
        }
        else
        {
            Debug.LogError("❌ ApiConfig를 찾을 수 없습니다. API 요청이 불가능합니다.");
        }
    }

    /// <summary>
    /// 승리 패널이 활성화될 때 랜덤 대사를 타이핑 효과로 표시하고, 서버에 승리 기록을 전송합니다.
    /// </summary>
    public void ShowVictoryText()
    {
        if (victoryTexts.Count > 0)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
            }
            int randomIndex = Random.Range(0, victoryTexts.Count);
            typingCoroutine = StartCoroutine(TypeText(victoryTexts[randomIndex]));
        }
        else
        {
            textComponent.text = "승리!";
        }

        // 서버에 매치 결과 전송
        StartCoroutine(SendMatchResult("WIN"));
        StartCoroutine(LeaveAfterDelay());
    }

    /// <summary>
    /// 텍스트를 한 글자씩 출력하는 타이핑 효과 코루틴
    /// </summary>
    private IEnumerator TypeText(string textToType)
    {
        textComponent.text = "";
        foreach (char letter in textToType.ToCharArray())
        {
            textComponent.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }
    }

    private IEnumerator LeaveAfterDelay()
    {
        yield return new WaitForSeconds(10f);
        if (settingCanvas != null)
        {
            settingCanvas.Leave();
        }
        else
        {
            Debug.LogError("VictoryResultText: SettingCanvas 참조가 인스펙터에 설정되지 않았습니다!");
        }
    }

    /// <summary>
    /// 서버에 매치 결과를 POST 요청으로 전송하는 코루틴
    /// </summary>
    private IEnumerator SendMatchResult(string result)
    {
        if (string.IsNullOrEmpty(_matchSaveApiUrl))
        {
            Debug.LogError("❌ [VictoryResultText] Match Save API URL이 설정되지 않았습니다.");
            yield break;
        }

        string accessToken = AuthManager.Instance?.AccessToken;
        if (string.IsNullOrEmpty(accessToken))
        {
            Debug.LogError("❌ [VictoryResultText] 액세스 토큰이 없습니다. 로그인 상태를 확인해주세요.");
            yield break;
        }

        // 익명 타입을 사용하여 간단한 JSON 객체 생성
        var payload = new { result = result };
        string jsonBody = JsonConvert.SerializeObject(payload);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest www = new UnityWebRequest(_matchSaveApiUrl, "POST"))
        {
            www.uploadHandler = new UploadHandlerRaw(bodyRaw);
            www.downloadHandler = new DownloadHandlerBuffer();
            www.SetRequestHeader("Content-Type", "application/json");
            www.SetRequestHeader("Authorization", "Bearer " + accessToken);

            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ 매치 결과 전송 성공: {result} - 응답: {www.downloadHandler.text}");
            }
            else
            {
                Debug.LogError($"❌ 매치 결과 전송 실패 ({result}): {www.error} (Code: {www.responseCode})");
                Debug.LogError($"서버 응답: {www.downloadHandler.text}");
            }
        }
    }
}
