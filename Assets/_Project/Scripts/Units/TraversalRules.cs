using System;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 이동 지점(담·창문·사다리 등) 규칙 수치. 코드는 이 값만 읽는다.
    /// 누가 쓸 수 있는가: 모두가 쓰는 종류는 여기(everyoneCan), 인물마다 더 쓰는 종류는 HeroData.traversals
    /// (능력·이동 설계 4·5절). 지나는 시간: 한 번 넘는 종류는 ③ 동작 길이, 오르내리는 종류는 속도.
    ///
    /// 에셋 만들기 (선택): Assets/_Project/Resources 폴더에서 Create → HistoryGame → Traversal Rules, 이름 "TraversalRules".
    /// 에셋이 없으면 아래 기본값으로 돈다.
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Traversal Rules", fileName = "TraversalRules")]
    public class TraversalRules : ScriptableObject
    {
        [Header("누가 쓸 수 있는가")]
        [Tooltip("모든 인물이 쓰는 종류 (기본 행동: 낮은 담·사다리, 걸어 둔 밧줄). 나머지는 HeroData.traversals")]
        public TraversalKind[] everyoneCan = { TraversalKind.LowWall, TraversalKind.Ladder, TraversalKind.Rope };

        [Tooltip("사람을 업고 있을 때도 지날 수 있는 종류")]
        public TraversalKind[] whileCarrying = { TraversalKind.LowWall };

        [Tooltip("적(사람·동물)이 지날 수 있는 종류. 비우면 적은 이동 지점을 쓰지 않고 돌아간다 (적은 넘는 동작이 없음)")]
        public TraversalKind[] enemiesCan = { };

        [Header("한 번 넘는 종류 — 지나는 시간(초) = ③ 동작 길이")]
        [Tooltip("1 낮은 담 (HG@Vault_Low)")]
        public float lowWallSeconds = 0.8f;

        [Tooltip("2 높은 담 (HG@Climb_High)")]
        public float highWallSeconds = 1.6f;

        [Tooltip("3 창문 (HG@Window)")]
        public float windowSeconds = 1.2f;

        [Header("넘을 때 몸이 오르는 높이 (m, 두 끝 중 높은 쪽 기준)")]
        public float lowWallArc = 0.6f;
        public float highWallArc = 2.0f;
        public float windowArc = 0.5f;

        [Header("오르내리는 종류 — 속도 (m/s, 동작은 반복)")]
        [Tooltip("4 사다리")]
        public float ladderSpeed = 1.2f;

        [Tooltip("5 트러스 매달리기 (옆으로)")]
        public float trussSpeed = 1.0f;

        [Tooltip("6 밧줄")]
        public float ropeSpeed = 0.9f;

        [Tooltip("7 개구멍: 포복 속도(HeroData.crouchSpeed)를 쓴다. 인물 값이 없을 때만 이 값")]
        public float dogHoleSpeed = 0.6f;

        [Tooltip("한 번 지나는 데 걸리는 가장 짧은 시간(초)")]
        public float minSeconds = 0.3f;

        [Header("받쳐 올리기 (능력·이동 설계 6절)")]
        [Tooltip("2 높은 담을 못 넘는 인물도, 동료가 그 담의 이쪽 끝 이 거리(m) 안에 멈춰 서 있으면 받쳐 올려 넘는다. 받쳐 준 동료는 따라 넘지 못한다(스스로 넘을 수 있는 인물은 따로 넘음)")]
        public float boostRadius = 1.5f;

        [Header("밧줄")]
        [Tooltip("걸어 둔 밧줄의 끝이 이 거리(m) 안에서 적(사람)의 시야 각도 안에 들어오면 적이 끊는다. 다시 걸어야 한다")]
        public float ropeNoticeDistance = 4f;

        [Header("길찾기에서 거르기 (NavMesh 영역)")]
        [Tooltip("1 낮은 담의 NavMesh 영역 번호. 7 개구멍까지 차례로 이어진다(기본 3~9). " +
                 "TraversalPoint가 같은 오브젝트의 NavMeshLink 영역을 이 번호로 바꾸고, 인물은 못 쓰는 종류의 영역을 길찾기에서 뺀다. " +
                 "0이면 거르지 않는다(못 쓰는 지점 앞에서 멈춤)")]
        public int firstNavMeshArea = 3;

        [Header("게임패드 직접 이동")]
        [Tooltip("스틱으로 움직일 때 이동 지점 끝에서 이 거리(m) 안이면, 그쪽으로 밀 때 넘어간다")]
        public float stickSnapDistance = 1.0f;

        [Range(0f, 1f), Tooltip("스틱 방향과 지점 방향이 이만큼 맞아야 넘어간다 (1 = 정확히 같은 방향)")]
        public float stickSnapDot = 0.6f;

        /// <summary>이 종류의 NavMesh 영역 번호 (거르지 않으면 -1)</summary>
        public int AreaFor(TraversalKind kind)
        {
            if (firstNavMeshArea <= 0 || kind == TraversalKind.None)
                return -1;
            int area = firstNavMeshArea + (int)kind - 1;
            return area <= 31 ? area : -1;
        }

        public bool EveryoneCan(TraversalKind kind) => kind == TraversalKind.None || Array.IndexOf(everyoneCan, kind) >= 0;
        public bool CanWhileCarrying(TraversalKind kind) => kind == TraversalKind.None || Array.IndexOf(whileCarrying, kind) >= 0;
        public bool EnemiesCan(TraversalKind kind) => kind == TraversalKind.None || Array.IndexOf(enemiesCan, kind) >= 0;

        /// <summary>allowed가 false인 종류의 영역을 mask에서 뺀다</summary>
        public int MaskWithout(int mask, Func<TraversalKind, bool> allowed)
        {
            for (int k = 1; k <= 7; k++)
            {
                var kind = (TraversalKind)k;
                int area = AreaFor(kind);
                if (area >= 0 && !allowed(kind))
                    mask &= ~(1 << area);
            }
            return mask;
        }

        /// <summary>적이 쓰는 영역 마스크</summary>
        public int EnemyMask(int mask) => MaskWithout(mask, EnemiesCan);

        static TraversalRules current;

        /// <summary>지금 쓰는 규칙. Resources/TraversalRules 에셋, 없으면 기본값</summary>
        public static TraversalRules Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<TraversalRules>("TraversalRules");
                    if (current == null)
                    {
                        current = CreateInstance<TraversalRules>();
                        current.name = "TraversalRules (기본값)";
                    }
                }
                return current;
            }
            set => current = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;
    }
}
