using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// Vivox Push-To-Talk service: Initialize/Login, Join channel, Transmit on/off.
    /// Designed to be idempotent and race-safe for reconnection scenarios.
    /// </summary>
    public class VivoxPTTService
    {
        private static VivoxPTTService _instance;
        public static VivoxPTTService Instance => _instance ??= new VivoxPTTService();

        private const string DefaultChannelName = "GlobalVoice";

        private bool _initialized;
        private bool _loggedIn;
        private bool _joined;
        private bool _transmitting;

        private readonly SemaphoreSlim _initGate = new SemaphoreSlim(1, 1);
        private Task _initTask;
        private readonly SemaphoreSlim _joinGate = new SemaphoreSlim(1, 1);

        private string _displayName = "Player";
        private string _channelName = DefaultChannelName;

        public bool IsReady => _initialized && _loggedIn && _joined;
        public bool IsTransmitting => _transmitting;

        public event Action<bool> OnReadyChanged;    // fired after init/login/join changes
        public event Action<string> OnChannelJoined; // channel name
        public event Action<bool> OnTransmitChanged; // true while transmitting

        private VivoxPTTService() { }

        public async Task InitializeAsync(string displayName)
        {
            if (_initialized && _loggedIn) return;
            _displayName = string.IsNullOrWhiteSpace(displayName) ? _displayName : displayName;

            await _initGate.WaitAsync();
            try
            {
                if (_initialized && _loggedIn) return;
                if (_initTask == null || _initTask.IsCanceled || _initTask.IsFaulted)
                {
                    _initTask = DoInitializeAsync();
                }
            }
            finally
            {
                _initGate.Release();
            }
            await _initTask;
        }

        private async Task DoInitializeAsync()
        {
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                await VivoxService.Instance.InitializeAsync();
                _initialized = true;

                var options = new LoginOptions { DisplayName = _displayName, EnableTTS = false };
                await VivoxService.Instance.LoginAsync(options);
                _loggedIn = true;

                OnReadyChanged?.Invoke(IsReady);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PTT/Service] Initialize failed: {ex.GetType().Name} - {ex.Message}");
                _initialized = false;
                _loggedIn = false;
                _joined = false;
                OnReadyChanged?.Invoke(IsReady);
                throw;
            }
        }

        public async Task<bool> JoinChannelAsync(string name)
        {
            if (!_initialized || !_loggedIn)
            {
                Debug.LogWarning("[PTT/Service] JoinChannelAsync called before initialize/login");
                return false;
            }

            string requested = string.IsNullOrWhiteSpace(name) ? _channelName : name;
            string sanitized = SanitizeChannelName(requested);
            if (!string.Equals(requested, sanitized, StringComparison.Ordinal))
            {
                Debug.LogWarning($"[PTT/Service] Sanitized channel name: '{requested}' → '{sanitized}'");
            }
            requested = sanitized;

            await _joinGate.WaitAsync();
            try
            {
                var active = VivoxService.Instance?.ActiveChannels;
                if ((_joined && string.Equals(requested, _channelName, StringComparison.Ordinal)) ||
                    (active != null && active.ContainsKey(requested)))
                {
                    _channelName = requested;
                    _joined = true;
                    OnChannelJoined?.Invoke(_channelName);
                    OnReadyChanged?.Invoke(IsReady);
                    _transmitting = false;
                    OnTransmitChanged?.Invoke(_transmitting);
                    return true;
                }

                _channelName = requested;

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        await VivoxService.Instance.JoinGroupChannelAsync(_channelName, ChatCapability.AudioOnly);
                        _joined = true;
                        OnChannelJoined?.Invoke(_channelName);
                        Debug.Log($"[PTT/Service] Joined channel: {_channelName}");
                        OnReadyChanged?.Invoke(IsReady);
                        TrySetInputMute(false);
                        _transmitting = false;
                        OnTransmitChanged?.Invoke(_transmitting);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[PTT/Service] JoinChannel attempt {attempt + 1} failed: {ex.GetType().Name} - {ex.Message}");
                        if (attempt == 0)
                        {
                            try { await VivoxService.Instance.LeaveAllChannelsAsync(); } catch { }
                            await Task.Delay(200);
                            continue;
                        }
                        _joined = false;
                        OnReadyChanged?.Invoke(IsReady);
                        return false;
                    }
                }

                return false;
            }
            finally
            {
                _joinGate.Release();
            }
        }

        public void SetTransmit(bool on)
        {
            // Local gate to minimize tail on release and speed on press
            try { TrySetInputMute(!on); } catch { }
            _ = SetTransmitAsync(on);
        }

        public async Task SetTransmitAsync(bool on)
        {
            if (VivoxService.Instance == null || !_joined) return;

            try
            {
                if (on && string.IsNullOrEmpty(_channelName))
                {
                    Debug.LogWarning("[PTT/Service] No channel to transmit to.");
                    return;
                }

                var mode = on ? TransmissionMode.Single : TransmissionMode.None;
                var targetChannel = on ? _channelName : null;

                await VivoxService.Instance.SetChannelTransmissionModeAsync(mode, targetChannel);
                _transmitting = on;
                OnTransmitChanged?.Invoke(_transmitting);
            }
            catch (System.InvalidOperationException ex) when (ex.Message.Contains("not initialized"))
            {
                Debug.LogWarning("[PTT/Service] Vivox not initialized; transmit skipped.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PTT/Service] Set TX mode failed; fallback to mute. {ex.Message}");
                TrySetInputMute(!on);
                _transmitting = on;
                OnTransmitChanged?.Invoke(_transmitting);
            }
        }

        private string SanitizeChannelName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return DefaultChannelName;
            }

            var trimmed = name.Trim();
            var builder = new StringBuilder(trimmed.Length);

            foreach (char c in trimmed)
            {
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(c);
                }
                else if (c == '-' || c == '_' || c == '.')
                {
                    builder.Append(c);
                }
                else if (char.IsWhiteSpace(c))
                {
                    if (builder.Length == 0 || builder[builder.Length - 1] == '_')
                    {
                        continue;
                    }
                    builder.Append('_');
                }
            }

            var sanitized = builder.ToString().Trim('_');
            if (string.IsNullOrEmpty(sanitized))
            {
                sanitized = DefaultChannelName;
            }

            if (sanitized.Length > 200)
            {
                sanitized = sanitized.Substring(0, 200);
            }

            return sanitized;
        }

        // Reflection helpers (SDK-version tolerant)
        private bool SafeIsInputDeviceMuted()
        {
            try
            {
                var svc = VivoxService.Instance;
                if (svc == null) return true;

                var t = svc.GetType();
                var prop = t.GetProperty("IsInputDeviceMuted") ?? t.GetProperty("InputDeviceMuted");
                if (prop != null)
                {
                    var val = prop.GetValue(svc);
                    if (val is bool b) return b;
                }
                var getter = t.GetMethod("GetInputDeviceMuted") ?? t.GetMethod("IsInputDeviceMuted");
                if (getter != null && getter.GetParameters().Length == 0)
                {
                    var val = getter.Invoke(svc, null);
                    if (val is bool b) return b;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PTT/Service] IsMuted check failed: {ex.Message}");
            }
            return true;
        }

        private void TrySetInputMute(bool muted)
        {
            try
            {
                var svc = VivoxService.Instance;
                if (svc == null)
                {
                    Debug.LogWarning("[PTT/Service] VivoxService.Instance가 null입니다. Mute 작업을 건너뜁니다.");
                    return;
                }
                var t = svc.GetType();

                var method = t.GetMethod("SetInputDeviceMuted");
                if (method != null)
                {
                    var pars = method.GetParameters();
                    if (pars.Length == 1 && pars[0].ParameterType == typeof(bool))
                    {
                        method.Invoke(svc, new object[] { muted });
                        return;
                    }
                }

                if (muted)
                {
                    var m = t.GetMethod("MuteInputDevice", Type.EmptyTypes) ?? t.GetMethod("MuteInput", Type.EmptyTypes);
                    if (m != null) { m.Invoke(svc, null); return; }
                }
                else
                {
                    var m = t.GetMethod("UnmuteInputDevice", Type.EmptyTypes) ?? t.GetMethod("UnmuteInput", Type.EmptyTypes);
                    if (m != null) { m.Invoke(svc, null); return; }
                }

                method = t.GetMethod("MuteInputDevice");
                if (method != null)
                {
                    var pars = method.GetParameters();
                    if (pars.Length == 1 && pars[0].ParameterType == typeof(bool))
                    {
                        method.Invoke(svc, new object[] { muted });
                        return;
                    }
                }

                var prop = t.GetProperty("IsInputDeviceMuted") ?? t.GetProperty("InputDeviceMuted");
                if (prop != null && prop.CanWrite)
                {
                    prop.SetValue(svc, muted);
                    return;
                }
            }
            catch (System.InvalidOperationException ex) when (ex.Message.Contains("not initialized"))
            {
                Debug.LogWarning("[PTT/Service] Vivox 서비스가 초기화되지 않았습니다. Mute 작업을 건너뜁니다.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PTT/Service] Set input mute not supported on this SDK: {ex.GetType().Name} - {ex.Message}");
            }
        }
    }
}

