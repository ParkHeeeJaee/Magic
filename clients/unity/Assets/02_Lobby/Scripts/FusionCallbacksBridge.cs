using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class FusionCallbacksBridge : MonoBehaviour, INetworkRunnerCallbacks
{
    public void OnSceneLoadStart(NetworkRunner r) => LoadingOverlay.Show("���� �� �ҷ����� �ߡ�");
    public void OnSceneLoadDone(NetworkRunner r) => LoadingOverlay.Hide();

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        // 로비에서는 AOI 처리가 필요하지 않음
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        // 로비에서는 AOI 처리가 필요하지 않음
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"👤 플레이어 참여: {player}");
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"👤 플레이어 퇴장: {player}");
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        Debug.Log($"🔌 NetworkRunner 종료: {shutdownReason}");
        LoadingOverlay.Hide();
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Debug.Log($"🔌 서버 연결 해제: {reason}");
        LoadingOverlay.Hide();
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        // 연결 요청 처리 (기본 동작)
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        Debug.LogError($"❌ 연결 실패: {reason}");
        LoadingOverlay.Hide();
    }

    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
    {
        // 사용자 시뮬레이션 메시지 처리 (필요시 구현)
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
    {
        // 신뢰할 수 있는 데이터 수신 처리 (필요시 구현)
    }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {
        // 신뢰할 수 있는 데이터 진행률 처리 (필요시 구현)
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        // 로비에서는 입력 처리가 필요하지 않음
        // 게임 씬에서는 각 플레이어의 NetworkBehaviour에서 입력 처리
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
        // 로비에서는 입력 처리가 필요하지 않음
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("🔌 서버 연결 성공");
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        // 세션 리스트 업데이트 처리 (필요시 구현)
    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
        // 커스텀 인증 응답 처리 (필요시 구현)
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
        // 호스트 마이그레이션 처리 (필요시 구현)
    }
    // ������ �ݹ��� ����� ��
}