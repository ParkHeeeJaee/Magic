using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    public sealed class SpawnPoints : MonoBehaviour
    {
        [Tooltip("0:A, 1:B  player spawn points")]
        public Transform[] Points;

        public bool TryGet(int index, out Transform t)
        {
            t = null;
            if (Points == null || Points.Length == 0) return false;
            index = Mathf.Clamp(index, 0, Points.Length - 1);
            t = Points[index];
            return t != null;
        }

        // A/B 포인트가 현재 ‘차있는지’(겹치는지) 검사
        public bool IsOccupied(int index, float radius, float height, LayerMask mask)
        {
            if (!TryGet(index, out var t) || t == null) return false;
            return OverlapsCapsule(t.position, radius, height, mask);
        }

        // A/B 포인트의 안전한 포즈(겹치면 주변 빈 자리) 반환
        public bool TryGetSafePose(int index, float radius, float height, LayerMask mask, out Pose pose)
        {
            pose = default;
            if (!TryGet(index, out var t) || t == null) return false;

            var pos = t.position;
            var rot = t.rotation;

            if (FindFreeNearby(pos, radius, height, mask, out var free))
                pos = free;

            pose = new Pose(pos, rot);
            return true;
        }

        // ---- 내부 유틸 (기존 SpawnUtil 대체) ----
        static bool FindFreeNearby(Vector3 basePos, float radius, float height, LayerMask mask, out Vector3 freePos)
        {
            const int   STEPS = 12;
            const float STEP_RADIUS = 0.5f;
            const float UP_OFFSET = 0.05f;

            var p = basePos + Vector3.up * UP_OFFSET;

            if (!OverlapsCapsule(p, radius, height, mask)) { freePos = p; return true; }

            for (int i = 0; i < STEPS; i++)
            {
                float ang = (360f / STEPS) * i * Mathf.Deg2Rad;
                var offset   = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * STEP_RADIUS;
                var candidate = p + offset;

                if (!OverlapsCapsule(candidate, radius, height, mask)) { freePos = candidate; return true; }
            }
            freePos = p; return false;
        }

        static bool OverlapsCapsule(Vector3 center, float radius, float height, LayerMask mask)
        {
            float half = Mathf.Max(0f, (height * 0.8f) - radius);
            Vector3 p1 = center + Vector3.up * half;
            Vector3 p2 = center - Vector3.up * half;

            // 1) 물리 콜라이더와의 겹침(환경/벽/콜라이더 플레이어)
            if (Physics.CheckCapsule(p1, p2, radius, mask, QueryTriggerInteraction.Ignore))
                return true;

            // 2) 보강: KCC/CharacterController만 있는 플레이어는 콜라이더가 없어 감지가 안 될 수 있음
            //    → 현재 씬의 Player 위치로 근접 여부를 판정(수평 거리)
            var players = Object.FindObjectsByType<Player>(FindObjectsSortMode.None);
            float minDist = Mathf.Max(radius * 2f, 0.6f);      // 수평 최소 거리(대략 어깨 너비 이상)
            float minDistSqr = minDist * minDist;

            foreach (var pl in players)
            {
                Vector3 pp = pl.transform.position;
                Vector3 d = pp - center; d.y = 0f;
                if (d.sqrMagnitude < minDistSqr)
                    return true;
            }

            return false;
        }


        private void Reset()
        {
            var a = transform.Find("SpawnPoint_A");
            var b = transform.Find("SpawnPoint_B");
            Points = new Transform[2] { a, b };
        }

    }
}
