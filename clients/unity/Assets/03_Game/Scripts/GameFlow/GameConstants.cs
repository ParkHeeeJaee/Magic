using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// 게임 전체에서 사용되는 상수값 정의
    /// 하드코딩 방지 및 게임 밸런스 조정 편의성 제공
    /// </summary>
    public static class GameConstants
    {
        // 플레이어 스탯 관련 상수
        public const float MAX_HP = 100f;
        public const float MAX_MANA = 100f;
        public const float MANA_COST_PER_SECOND = 5.0f;
        
        // 주문 시전 관련 상수
        public const float MAX_CAST_TIME = 8.0f;
        public const float MIN_CAST_DURATION = 0.1f;
        
        // 주문 효과 임계값
        public const float POWERFUL_SPELL_THRESHOLD = 2.0f;
        public const float NORMAL_SPELL_THRESHOLD = 1.0f;
        
        // UI 업데이트 관련 상수
        public const float UI_UPDATE_SMOOTHING = 0.15f;
        
        // 네트워크 및 초기화 관련 상수
        public const float NETWORK_INITIALIZATION_WAIT = 2.0f;
        public const float OPPONENT_SEARCH_INTERVAL = 1.0f;
        public const float UI_SETUP_TIMEOUT = 3.0f;
        
        // Vivox 관련 상수
        public const int VIVOX_MAX_WAIT_TIME_MS = 30000; // 30초
        public const int VIVOX_CHECK_INTERVAL_MS = 500;  // 0.5초
        public const int VIVOX_STATUS_LOG_INTERVAL_MS = 5000; // 5초
        public const int VIVOX_CHANNEL_STABILIZATION_MS = 2000; // 2초
        
        // 오디오 검증 관련 상수
        public const float AUDIO_SILENCE_THRESHOLD = 0.0001f;
        public const float AUDIO_LOW_AMPLITUDE_THRESHOLD = 0.01f;
        public const int AUDIO_VALIDATION_SAMPLE_SIZE = 1024;
        
        // 오디오 재생 설정
        public const float AUDIO_VOLUME_FULL = 1.0f;
        public const float AUDIO_SPATIAL_BLEND_2D = 0f;
        public const int AUDIO_DEFAULT_PRIORITY = 128;
        
        // 게임 플레이 관련
        public const string DEFAULT_SESSION_NAME = "DefaultGame";
        public const string GAME_CHANNEL_PREFIX = "GameRoom_";

        // 플레이어 연결 제한
        public const int MAX_PLAYERS_PER_GAME = 2;
        public const string GAME_FULL_MESSAGE = "게임이 가득 참 (최대 2명)";
    }
}