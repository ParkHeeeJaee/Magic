using System;
using System.Collections.Concurrent;
using UnityEngine;

/// <summary>
/// 백그라운드 스레드에서 메인 스레드로 작업을 전달하는 디스패처
/// </summary>
public class UnityMainThreadDispatcher : MonoBehaviour
{
    private static UnityMainThreadDispatcher _instance;
    private readonly ConcurrentQueue<Action> _actionQueue = new ConcurrentQueue<Action>();

    public static UnityMainThreadDispatcher Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<UnityMainThreadDispatcher>();
                if (_instance == null)
                {
                    // 자동으로 GameObject 생성
                    var go = new GameObject("UnityMainThreadDispatcher");
                    _instance = go.AddComponent<UnityMainThreadDispatcher>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // 큐에서 작업을 꺼내서 메인 스레드에서 실행
        while (_actionQueue.TryDequeue(out Action action))
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"MainThreadDispatcher 작업 실행 오류: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// 백그라운드 스레드에서 호출하여 메인 스레드에서 실행할 작업을 큐에 추가
    /// </summary>
    public void Enqueue(Action action)
    {
        if (action != null)
        {
            _actionQueue.Enqueue(action);
        }
    }

    /// <summary>
    /// 메인 스레드에서 실행 중인지 확인
    /// </summary>
    public static bool IsMainThread => System.Threading.Thread.CurrentThread.ManagedThreadId == 1;
}