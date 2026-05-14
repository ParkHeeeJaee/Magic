// CoroutineHost.cs
using UnityEngine;
using System.Collections;

public sealed class CoroutineHost : MonoBehaviour
{
    static CoroutineHost _inst;
    public static Coroutine StartTask(IEnumerator routine)
    {
        if (_inst == null)
        {
            var go = new GameObject("[CoroutineHost]");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<CoroutineHost>();
        }
        return _inst.StartCoroutine(routine);
    }
}
