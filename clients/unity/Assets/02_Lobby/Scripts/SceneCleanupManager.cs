using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

/// <summary>
/// 씬 전환 시 중복 오브젝트를 정리하는 매니저
/// </summary>
public class SceneCleanupManager : MonoBehaviour
{
    private void Start()
    {
        // 씬 로드 완료 후 중복 오브젝트 정리
        CleanupDuplicateComponents();
    }
    
    /// <summary>
    /// 중복된 컴포넌트들을 정리
    /// </summary>
    private void CleanupDuplicateComponents()
    {
        CleanupDuplicateAudioListeners();
        CleanupDuplicateEventSystems();
    }
    
    /// <summary>
    /// 중복된 AudioListener 정리
    /// </summary>
    private void CleanupDuplicateAudioListeners()
    {
        var audioListeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (audioListeners.Length > 1)
        {
            Debug.Log($"🧹 중복된 AudioListener 발견: {audioListeners.Length}개, 정리 중...");
            
            // 첫 번째 AudioListener만 남기고 나머지 제거
            for (int i = 1; i < audioListeners.Length; i++)
            {
                if (audioListeners[i] != null)
                {
                    Debug.Log($"🗑️ AudioListener 제거: {audioListeners[i].gameObject.name}");
                    Destroy(audioListeners[i]);
                }
            }
        }
    }
    
    /// <summary>
    /// 중복된 EventSystem 정리
    /// </summary>
    private void CleanupDuplicateEventSystems()
    {
        var eventSystems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        if (eventSystems.Length > 1)
        {
            Debug.Log($"🧹 중복된 EventSystem 발견: {eventSystems.Length}개, 정리 중...");
            
            // 첫 번째 EventSystem만 남기고 나머지 제거
            for (int i = 1; i < eventSystems.Length; i++)
            {
                if (eventSystems[i] != null)
                {
                    Debug.Log($"🗑️ EventSystem 제거: {eventSystems[i].gameObject.name}");
                    Destroy(eventSystems[i].gameObject);
                }
            }
        }
    }
}
