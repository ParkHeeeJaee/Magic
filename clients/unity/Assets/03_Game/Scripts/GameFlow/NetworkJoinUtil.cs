// Assets/04_Shared/Scripts/Net/NetworkJoinUtil.cs
using System.Collections.Generic;
using Fusion;

namespace Starter.Shared.Net
{
    public static class NetworkJoinUtil
    {
        /// 모든 클라이언트에서 동일하게 계산되는 슬롯 인덱스(0:A, 1:B)
        public static int GetStableJoinIndex(NetworkRunner runner)
        {
            var list = new List<PlayerRef>(runner.ActivePlayers);
            // Fusion 2 대부분 RawEncoded 존재. 없으면 GetHashCode 폴백.
            list.Sort((a, b) =>
            {
                try { return a.RawEncoded.CompareTo(b.RawEncoded); }
                catch { return a.GetHashCode().CompareTo(b.GetHashCode()); }
            });

            int idx = list.IndexOf(runner.LocalPlayer);
            return (idx <= 0) ? 0 : 1;
        }
    }
}
