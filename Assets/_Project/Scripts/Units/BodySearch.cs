using System;
using HistoryGame.Enemies;

namespace HistoryGame.Units
{
    /// <summary>
    /// 몸수색 규칙 (결정 기록 2026-12-18, 특수기술·아이템 5-2 밀정 수첩 규칙과 같음).
    /// 몸수색이 일어나는 때(지금): 적에게 붙잡힐 때, 검문소에서 위조 통행증이 들킬 때.
    ///  - 기밀문서(암호문)와 격자판을 한 사람이 둘 다 지녔으면 → 격자판을 빼앗기고 의심 최대
    ///  - 밀정 수첩을 지녔으면 → 의심 최대 (수첩은 빼앗기지 않음)
    /// "의심 최대" = 몸수색한 적이 그 사람을 수색 단계로 쫓는다 (EnemyController.SuspectUnit).
    /// 따로 들고 있으면 한쪽이 수색당해도 적은 뜻을 모른다 → 두 사람이 떨어져 다닐 이유.
    /// </summary>
    public static class BodySearch
    {
        /// <summary>몸수색에서 격자판을 빼앗겼을 때 (유닛)</summary>
        public static event Action<Unit> CipherGridConfiscated;

        /// <summary>몸수색에서 수상한 물건이 나왔을 때 (유닛, 격자판을 빼앗겼나, 밀정 수첩이 나왔나)</summary>
        public static event Action<Unit, bool, bool> Found;

        /// <summary>
        /// 몸수색을 한다. searcher가 있으면 그 적의 의심을 최대로 올린다(없으면 이미 쫓고 있는 경우).
        /// 무엇이 나왔으면 true.
        /// </summary>
        public static bool Apply(Unit unit, EnemyController searcher)
        {
            if (unit == null)
                return false;

            bool gridTaken = false;
            if (unit.CarriesDocuments && unit.HasCipherGrid)
            {
                unit.HasCipherGrid = false;
                gridTaken = true;
                CipherGridConfiscated?.Invoke(unit);
                Hero.Announce(unit, "몸수색에 걸렸다 — 암호문과 격자판을 함께 지녀 격자판을 빼앗겼다");
            }

            bool notebook = unit.HasSpyNotebook;
            if (notebook)
                Hero.Announce(unit, "몸수색에 걸렸다 — 밀정 수첩이 나와 의심을 산다");

            if (!gridTaken && !notebook)
                return false;

            if (searcher != null && !unit.IsCaptured)
                searcher.SuspectUnit(unit);
            Found?.Invoke(unit, gridTaken, notebook);
            return true;
        }
    }
}
