// MatchHistoryItemUI.cs
using UnityEngine;
using TMPro;
using System;

// 이 스크립트를 프리팹의 최상위 부모에 붙여줍니다.
public class MatchHistoryItemUI : MonoBehaviour
{
    // ⭐️ 인스펙터에서 직접 드래그하여 연결할 변수들
    public TMP_Text resultText;
    public TMP_Text dateText;
    public TMP_Text matchIdText;
    public TMP_Text userIdText;
    public TMP_Text userNicknameText;
    public GameObject winImage; // 승리 시 활성화할 이미지
    public GameObject loseImage; // 패배 시 활성화할 이미지
    
    // ⭐️ 데이터 저장을 위한 변수들 (외부에서 읽기 전용으로 접근 가능)

    public int matchId { get; private set; }
    public int userId { get; private set; }
    public string userNickname { get; private set; }

    void Awake()
    {
        // 시작 시 두 이미지를 모두 비활성화하여 원치 않는 노출을 방지합니다.
        if (winImage != null) winImage.SetActive(false);
        if (loseImage != null) loseImage.SetActive(false);
    }

    // MypageManager가 호출할 함수. 데이터를 받아 UI를 설정합니다.
    public void Setup(MypageManager.MatchData match, int index, int totalCount) // MypageManager의 public MatchData를 사용하도록 명시
    {
        // 0. 데이터 저장
        this.matchId = match.id;
        this.userId = match.userId;
        this.userNickname = match.userNickname;

        // 1. 결과(result) 값에 따라 UI 설정
        resultText.text = match.result;
        bool isWin = match.result.ToUpper() == "WIN";
        resultText.color = isWin ? Color.blue : Color.red;

        // 승리/패배 이미지 활성화/비활성화
        if (winImage != null) winImage.SetActive(isWin);
        if (loseImage != null) loseImage.SetActive(!isWin);

        // 2. 추가 정보 UI 텍스트 설정 (null 체크 포함)
        if (matchIdText != null) matchIdText.text = (totalCount - index).ToString();
        if (userIdText != null) userIdText.text = $"유저 ID: {match.userId}";
        // if (userIdText != null) userIdText.text = $"User ID: {match.userId}"; // 중복된 줄이므로 주석 처리 또는 제거
        if (userNicknameText != null) userNicknameText.text = match.userNickname;

        // 2. 시간(createdAt) 값 파싱 및 변환 후 설정
        try
        {
            DateTime parsedDate = DateTime.Parse(match.createdAt);
            // 서버에서 받은 시간(UTC 추정)이 한국 표준시(KST)보다 9시간 느리게 나오는 문제를 보정합니다.
            DateTime adjustedDate = parsedDate.AddHours(9);
            dateText.text = adjustedDate.ToString("yyyy년 MM월 dd일 HH시 mm분");
        }
        catch (FormatException)
        {
            dateText.text = match.createdAt;
        }
    }

    // 하위 호환성을 위한 기존 Setup 메서드 오버로드
    public void Setup(MypageManager.MatchData match)
    {
        Setup(match, 0, 1); // 기본값으로 호출
    }
}