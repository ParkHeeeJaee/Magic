using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;

public static class SceneReturnHelper
{
    public static IEnumerator ReturnToLobby(string lobbySceneName = "LobbyScene",
                                            float runnerShutdownTimeout = 5f)
    {
        // 1) 로딩 오버레이 표시 (입력 차단 & 커서 해제)
        LoadingOverlay.Show("로비로 이동 중…");

        // 2) 실행 중인 모든 Runner 종료
        var runners = Object.FindObjectsByType<NetworkRunner>(FindObjectsSortMode.None);
        foreach (var r in runners)
        {
            if (r != null && r.IsRunning) r.Shutdown(); // Fusion 러너 정상 종료
        }

        // 3) 러너 종료 대기 (타임아웃 포함)
        float t = 0f;
        while (t < runnerShutdownTimeout)
        {
            bool anyRunning = runners.Any(r => r != null && r.IsRunning);
            if (!anyRunning) break;
            t += 0.1f;
            yield return new WaitForSecondsRealtime(0.1f);
        }

        // 4) 로비 씬 비동기 로드
        //    비동기로 로드하면 프레임 스톨을 줄이고, 로딩 화면이 자연스럽게 유지됩니다.
        AsyncOperation op = SceneManager.LoadSceneAsync(lobbySceneName);
        // 혹시 어디선가 false로 바뀌는 걸 대비해 매 프레임 true 보정
        op.allowSceneActivation = true; // 기본 true지만 명시해둡니다.

        // 4) 진행도/대기 로깅 + 타임아웃 처리
        float loadT = 0f;
        while (!op.isDone)
        {
            // 0.9에서 Activation 대기 중인지 확인
            if (op.progress >= 0.9f && !op.allowSceneActivation)
            {
                Debug.LogWarning("[ReturnToLobby] Activation이 막혀 allowSceneActivation이 false 입니다. true로 전환합니다.");
                op.allowSceneActivation = true; // 큐 정체 방지.
            }

            loadT += Time.unscaledDeltaTime;

            if (loadT > 15f && op.progress >= 0.9f)
            {
                Debug.LogWarning("[ReturnToLobby] 로딩 타임아웃 발생. 강제로 활성화 시도합니다.");
                op.allowSceneActivation = true;
            }

            yield return null;
        }

        // 5) 로딩 진행 동안 대기
        while (!op.isDone)
            yield return null;
        LoadingOverlay.Hide();
    }
}
