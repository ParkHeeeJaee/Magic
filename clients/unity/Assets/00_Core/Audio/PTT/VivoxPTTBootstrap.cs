using System.Threading.Tasks;
using UnityEngine;
using Fusion;
using Unity.Services.Vivox;

namespace Starter.ThirdPersonCharacter
{
    [DisallowMultipleComponent]
    public class VivoxPTTBootstrap : MonoBehaviour
    {
        [Header("Vivox Settings")]
        [SerializeField] private string displayName = "Player";
        [SerializeField] private bool autoJoinOnStart = true;
        [SerializeField] private bool useFusionSessionAsChannel = true;
        [SerializeField] private string fallbackChannelName = "GlobalVoice";

        private async void Start()
        {
            Debug.Log("[PTT/Bootstrap] Start");
            await SafeInitAndJoin();
            VivoxPTTService.Instance.SetTransmit(false); // start safe
        }

        private async Task SafeInitAndJoin()
        {
            try
            {
                await VivoxPTTService.Instance.InitializeAsync(displayName);
                if (!autoJoinOnStart) return;

                string channel = fallbackChannelName;
                if (useFusionSessionAsChannel)
                {
                    var session = await ResolveFusionSessionName(3000);
                    if (!string.IsNullOrWhiteSpace(session))
                    {
                        channel = session;
                    }
                }
                await VivoxPTTService.Instance.JoinChannelAsync(channel);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[PTT/Bootstrap] Init/join failed: {ex.GetType().Name} - {ex.Message}");
            }
        }

        private async Task<string> ResolveFusionSessionName(int timeoutMs)
        {
            int elapsed = 0;
            const int step = 200;
            while (elapsed < timeoutMs)
            {
                var runner = FindFirstObjectByType<NetworkRunner>();
                if (runner != null && runner.IsRunning && runner.SessionInfo != null)
                {
                    return runner.SessionInfo.Name ?? fallbackChannelName;
                }
                await Task.Delay(step);
                elapsed += step;
            }
            return fallbackChannelName;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                try { VivoxPTTService.Instance.SetTransmit(false); } catch { }
            }
            else
            {
                TryReconnectIfNeeded();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                try { VivoxPTTService.Instance.SetTransmit(false); } catch { }
            }
            else
            {
                TryReconnectIfNeeded();
            }
        }

        private async void OnApplicationQuit() => await SafeCleanupAsync();
        private async void OnDestroy() => await SafeCleanupAsync();

        private async Task SafeCleanupAsync()
        {
            try
            {
                if (VivoxService.Instance != null)
                {
                    try { await VivoxService.Instance.LeaveAllChannelsAsync(); } catch { }
                    try { await VivoxService.Instance.LogoutAsync(); } catch { }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[PTT/Bootstrap] Cleanup failed: {ex.GetType().Name} - {ex.Message}");
            }
        }

        private bool reconnecting;
        private async void TryReconnectIfNeeded()
        {
            if (reconnecting || VivoxPTTService.Instance.IsReady) return;
            reconnecting = true;
            try
            {
                int[] delays = { 400, 800, 1600 };
                foreach (var d in delays)
                {
                    try
                    {
                        await VivoxPTTService.Instance.InitializeAsync(displayName);
                        if (!VivoxPTTService.Instance.IsReady)
                        {
                            var channel = useFusionSessionAsChannel ? await ResolveFusionSessionName(1000) : fallbackChannelName;
                            await VivoxPTTService.Instance.JoinChannelAsync(channel);
                        }
                        if (VivoxPTTService.Instance.IsReady)
                        {
                            Debug.Log("[PTT/Bootstrap] Reconnected to voice");
                            break;
                        }
                    }
                    catch { }
                    await Task.Delay(d);
                }
            }
            finally
            {
                reconnecting = false;
            }
        }
    }
}

