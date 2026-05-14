using UnityEngine;
using System;

/// <summary>
/// STT 시스템 전용 콘솔 로거
/// 개발자 친화적인 형식으로 STT 관련 이벤트를 추적
/// </summary>
public static class STTLogger
{
    // 로그 레벨
    public enum LogLevel
    {
        Debug,    // 세부 디버깅 정보
        Info,     // 일반 정보
        Warning,  // 경고
        Error,    // 오류
        Critical  // 치명적 오류
    }

    // 로그 카테고리
    public enum LogCategory
    {
        Connection,  // WebSocket 연결
        Microphone,  // 마이크 제어
        PTT,         // PTT 상태
        Audio,       // 오디오 처리
        Network,     // 네트워크 통신
        Performance, // 성능 메트릭
        Integration  // 통합 시스템
    }

    private static bool enableLogging = true;
    private static LogLevel minLogLevel = LogLevel.Warning;  // Debug, Info 로그 비활성화

    // 색상 코드
    private static readonly string[] LogColors = {
        "#A0A0A0", // Debug - 회색
        "#FFFFFF", // Info - 흰색
        "#FFAA00", // Warning - 주황색
        "#FF4444", // Error - 빨간색
        "#FF0000"  // Critical - 진한 빨간색
    };

    // 카테고리 이모지
    private static readonly string[] CategoryEmojis = {
        "🌐", // Connection
        "🎤", // Microphone
        "📻", // PTT
        "🔊", // Audio
        "📡", // Network
        "⚡", // Performance
        "🔗"  // Integration
    };

    /// <summary>
    /// STT 로거 활성화/비활성화
    /// </summary>
    public static void SetEnabled(bool enabled)
    {
        enableLogging = enabled;
    }

    /// <summary>
    /// 최소 로그 레벨 설정
    /// </summary>
    public static void SetMinLogLevel(LogLevel level)
    {
        minLogLevel = level;
    }

    /// <summary>
    /// 디버그 로그
    /// </summary>
    public static void Debug(LogCategory category, string message)
    {
        Log(LogLevel.Debug, category, message);
    }

    /// <summary>
    /// 정보 로그
    /// </summary>
    public static void Info(LogCategory category, string message)
    {
        Log(LogLevel.Info, category, message);
    }

    /// <summary>
    /// 경고 로그
    /// </summary>
    public static void Warning(LogCategory category, string message)
    {
        Log(LogLevel.Warning, category, message);
    }

    /// <summary>
    /// 오류 로그
    /// </summary>
    public static void Error(LogCategory category, string message)
    {
        Log(LogLevel.Error, category, message);
    }

    /// <summary>
    /// 치명적 오류 로그
    /// </summary>
    public static void Critical(LogCategory category, string message)
    {
        Log(LogLevel.Critical, category, message);
    }

    /// <summary>
    /// 성능 메트릭 로그
    /// </summary>
    public static void Performance(string metric, float value, string unit = "")
    {
        if (!enableLogging || LogLevel.Info < minLogLevel) return;

        string formattedValue = unit.Contains("ms") ? $"{value:F1}" : $"{value:F2}";
        string message = $"{metric}: {formattedValue}{unit}";

        Log(LogLevel.Info, LogCategory.Performance, message);
    }

    /// <summary>
    /// PTT 상태 변경 로그
    /// </summary>
    public static void PTTStateChange(bool enabled, string source = "")
    {
        string sourceText = string.IsNullOrEmpty(source) ? "" : $" ({source})";
        string status = enabled ? "ON" : "OFF";
        string emoji = enabled ? "🟢" : "🔴";

        Info(LogCategory.PTT, $"{emoji} PTT {status}{sourceText}");
    }

    /// <summary>
    /// 마이크 상태 로그
    /// </summary>
    public static void MicrophoneState(bool active, string details = "")
    {
        string emoji = active ? "🎤" : "🔇";
        string status = active ? "ACTIVE" : "INACTIVE";
        string detailsText = string.IsNullOrEmpty(details) ? "" : $" - {details}";

        Info(LogCategory.Microphone, $"{emoji} Microphone {status}{detailsText}");
    }

    /// <summary>
    /// 연결 상태 로그
    /// </summary>
    public static void ConnectionState(bool connected, string url = "", string details = "")
    {
        string emoji = connected ? "✅" : "❌";
        string status = connected ? "CONNECTED" : "DISCONNECTED";
        string urlText = string.IsNullOrEmpty(url) ? "" : $" to {url}";
        string detailsText = string.IsNullOrEmpty(details) ? "" : $" - {details}";

        Info(LogCategory.Connection, $"{emoji} {status}{urlText}{detailsText}");
    }

    /// <summary>
    /// 오디오 데이터 전송 로그
    /// </summary>
    public static void AudioTransmission(int bytes, float rms = -1)
    {
        string rmsText = rms >= 0 ? $", RMS: {rms:F3}" : "";
        Debug(LogCategory.Audio, $"📤 Sent {bytes} bytes{rmsText}");
    }

    /// <summary>
    /// 큐 상태 로그
    /// </summary>
    public static void QueueState(int queueSize, string action = "")
    {
        string actionText = string.IsNullOrEmpty(action) ? "" : $" ({action})";
        Debug(LogCategory.Audio, $"📦 Queue: {queueSize} samples{actionText}");
    }

    /// <summary>
    /// 재연결 시도 로그
    /// </summary>
    public static void ReconnectionAttempt(int attempt, int maxAttempts, int delayMs)
    {
        Warning(LogCategory.Network, $"🔄 Reconnection attempt {attempt}/{maxAttempts} (delay: {delayMs}ms)");
    }

    /// <summary>
    /// 통합 시스템 상태 로그
    /// </summary>
    public static void IntegrationState(string system, bool ready, string details = "")
    {
        string emoji = ready ? "✅" : "⚠️";
        string status = ready ? "READY" : "NOT READY";
        string detailsText = string.IsNullOrEmpty(details) ? "" : $" - {details}";

        Info(LogCategory.Integration, $"{emoji} {system} {status}{detailsText}");
    }

    /// <summary>
    /// 메인 로그 메서드
    /// </summary>
    private static void Log(LogLevel level, LogCategory category, string message)
    {
        if (!enableLogging || level < minLogLevel) return;

        string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        string levelName = level.ToString().ToUpper();
        string categoryEmoji = CategoryEmojis[(int)category];
        string categoryName = category.ToString().ToUpper();
        string color = LogColors[(int)level];

        // 포맷: [시간] [레벨] 🎤 [카테고리] 메시지
        string formattedMessage = $"<color={color}>[{timestamp}] [{levelName}] {categoryEmoji} [{categoryName}] {message}</color>";

        switch (level)
        {
            case LogLevel.Debug:
                UnityEngine.Debug.Log(formattedMessage);
                break;
            case LogLevel.Info:
                UnityEngine.Debug.Log(formattedMessage);
                break;
            case LogLevel.Warning:
                UnityEngine.Debug.LogWarning(formattedMessage);
                break;
            case LogLevel.Error:
            case LogLevel.Critical:
                UnityEngine.Debug.LogError(formattedMessage);
                break;
        }
    }

    /// <summary>
    /// 시스템 시작 배너 출력
    /// </summary>
    public static void PrintStartupBanner()
    {
        Info(LogCategory.Integration, "");
        Info(LogCategory.Integration, "╔══════════════════════════════════════╗");
        Info(LogCategory.Integration, "║        🎤 STT 시스템 시작됨 🎤        ║");
        Info(LogCategory.Integration, "╠══════════════════════════════════════╣");
        Info(LogCategory.Integration, "║  통합 PTT + STT 클라이언트 활성화    ║");
        Info(LogCategory.Integration, "║  개발자: SuperClaude Framework      ║");
        Info(LogCategory.Integration, "╚══════════════════════════════════════╝");
        Info(LogCategory.Integration, "");
    }

    /// <summary>
    /// 설정 상태 출력
    /// </summary>
    public static void PrintConfiguration(string serverUrl, int sampleRate, int chunkMs, bool keepAlive)
    {
        Info(LogCategory.Integration, "📋 STT 설정:");
        Info(LogCategory.Integration, $"   └── 서버: {serverUrl}");
        Info(LogCategory.Integration, $"   └── 샘플레이트: {sampleRate} Hz");
        Info(LogCategory.Integration, $"   └── 청크 크기: {chunkMs} ms");
        Info(LogCategory.Integration, $"   └── KeepAlive: {(keepAlive ? "활성화" : "비활성화")}");
    }
}