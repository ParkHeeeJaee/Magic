// Scripts/Events/GameEvents.cs
using System;
using UnityEngine;

/// <summary>
/// 게임 전역 이벤트 시스템
/// </summary>
public static class GameEvents
{
    // Player Stats Events
    public static Action<float, float> OnPlayerHpChanged;
    public static Action<float, float> OnPlayerManaChanged;
    public static Action<float, float> OnOpponentHpChanged;

    // Casting Events
    public static Action<float> OnCastingProgressChanged;
    public static Action OnCastingStarted;
    public static Action OnCastingCompleted;
    public static Action OnCastingCancelled;

    // Game State Events
    public static Action<string> OnGameResult;
    public static Action OnGameStarted;
    public static Action OnGameEnded;
    public static Action OnGamePaused;
    public static Action OnGameResumed;

    // Network Events
    public static Action OnNetworkConnected;
    public static Action OnNetworkDisconnected;
    public static Action<string> OnNetworkError;

    // Menu Events
    public static Action OnMenuOpened;
    public static Action OnMenuClosed;
    public static Action OnSettingsOpened;
    public static Action OnSettingsClosed;

    /// <summary>
    /// 플레이어 HP 변경 알림
    /// </summary>
    public static void PlayerHpChanged(float currentHp, float maxHp)
    {
        OnPlayerHpChanged?.Invoke(currentHp, maxHp);
    }

    /// <summary>
    /// 플레이어 마나 변경 알림
    /// </summary>
    public static void PlayerManaChanged(float currentMana, float maxMana)
    {
        OnPlayerManaChanged?.Invoke(currentMana, maxMana);
    }

    /// <summary>
    /// 상대방 HP 변경 알림
    /// </summary>
    public static void OpponentHpChanged(float currentHp, float maxHp)
    {
        OnOpponentHpChanged?.Invoke(currentHp, maxHp);
    }

    /// <summary>
    /// 캐스팅 진행도 변경 알림
    /// </summary>
    public static void CastingProgressChanged(float progress)
    {
        OnCastingProgressChanged?.Invoke(progress);
    }

    /// <summary>
    /// 캐스팅 시작 알림
    /// </summary>
    public static void CastingStarted()
    {
        OnCastingStarted?.Invoke();
    }

    /// <summary>
    /// 캐스팅 완료 알림
    /// </summary>
    public static void CastingCompleted()
    {
        OnCastingCompleted?.Invoke();
    }

    /// <summary>
    /// 캐스팅 취소 알림
    /// </summary>
    public static void CastingCancelled()
    {
        OnCastingCancelled?.Invoke();
    }

    /// <summary>
    /// 게임 결과 알림
    /// </summary>
    public static void GameResult(string result)
    {
        OnGameResult?.Invoke(result);
    }

    /// <summary>
    /// 게임 시작 알림
    /// </summary>
    public static void GameStarted()
    {
        OnGameStarted?.Invoke();
    }

    /// <summary>
    /// 게임 종료 알림
    /// </summary>
    public static void GameEnded()
    {
        OnGameEnded?.Invoke();
    }

    /// <summary>
    /// 게임 일시정지 알림
    /// </summary>
    public static void GamePaused()
    {
        OnGamePaused?.Invoke();
    }

    /// <summary>
    /// 게임 재개 알림
    /// </summary>
    public static void GameResumed()
    {
        OnGameResumed?.Invoke();
    }

    /// <summary>
    /// 네트워크 연결 알림
    /// </summary>
    public static void NetworkConnected()
    {
        OnNetworkConnected?.Invoke();
    }

    /// <summary>
    /// 네트워크 연결 해제 알림
    /// </summary>
    public static void NetworkDisconnected()
    {
        OnNetworkDisconnected?.Invoke();
    }

    /// <summary>
    /// 네트워크 에러 알림
    /// </summary>
    public static void NetworkError(string errorMessage)
    {
        OnNetworkError?.Invoke(errorMessage);
    }

    /// <summary>
    /// 메뉴 열림 알림
    /// </summary>
    public static void MenuOpened()
    {
        OnMenuOpened?.Invoke();
    }

    /// <summary>
    /// 메뉴 닫힘 알림
    /// </summary>
    public static void MenuClosed()
    {
        OnMenuClosed?.Invoke();
    }

    /// <summary>
    /// 설정 열림 알림
    /// </summary>
    public static void SettingsOpened()
    {
        OnSettingsOpened?.Invoke();
    }

    /// <summary>
    /// 설정 닫힘 알림
    /// </summary>
    public static void SettingsClosed()
    {
        OnSettingsClosed?.Invoke();
    }
}