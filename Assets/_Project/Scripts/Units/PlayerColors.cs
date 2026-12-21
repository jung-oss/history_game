using HistoryGame.Missions;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 1P·2P 대표 색 (결정 기록 2026-12-18): 화면 분할선·선택 원판·동료 위치 표시를 인물 테두리 색에 맞춘다.
    /// 값은 ④의 OutlineColors 데이터(아군 칸)에서 읽는다. 색약 모드도 그대로 따른다.
    /// 씬의 인물 테두리(UnitOutline)가 그 데이터를 쓰고 있으면 메모리에 올라와 있어 여기서 찾는다.
    /// 아직 없으면(테두리를 붙이지 않은 시험 씬) 결정 기록의 색을 쓴다.
    /// </summary>
    public static class PlayerColors
    {
        static readonly Color Fallback1P = new(0.25f, 0.50f, 1.00f);
        static readonly Color Fallback2P = new(0.55f, 0.88f, 1.00f);

        static OutlineColors source;
        static bool searched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            source = null;
            searched = false;
        }

        /// <summary>테두리 색 데이터가 있으면 그 색을 준다</summary>
        public static bool TryGet(int ownerIndex, out Color color)
        {
            var colors = Source();
            if (colors == null)
            {
                color = default;
                return false;
            }
            color = colors.Hero(ownerIndex).color;
            color.a = 1f;
            return true;
        }

        /// <summary>플레이어 대표 색 (0 = 1P, 1 = 2P). 데이터가 없으면 결정 기록의 색</summary>
        public static Color Get(int ownerIndex)
        {
            if (TryGet(ownerIndex, out var c))
                return c;
            return ownerIndex <= 0 ? Fallback1P : Fallback2P;
        }

        static OutlineColors Source()
        {
            if (source != null)
                return source;
            if (searched && Time.frameCount % 60 != 0)
                return null; // 없을 때는 1초에 한 번쯤만 다시 찾는다
            searched = true;
            var found = Resources.FindObjectsOfTypeAll<OutlineColors>();
            if (found != null && found.Length > 0)
                source = found[0];
            return source;
        }
    }
}
