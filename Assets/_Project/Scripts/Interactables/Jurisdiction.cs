using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 통행증·검문소의 관할 (2026-12-12 확정: 3종).
    /// 관할이 맞지 않는 통행증은 낼 수 없다. 국기·실제 관인 대신 가상 문양을 쓴다.
    /// </summary>
    public enum Jurisdiction
    {
        /// <summary>일본 경찰용 — 붉은 도장. 순사·헌병·영사관 경찰</summary>
        JapanesePolice = 0,

        /// <summary>중국 관헌용 — 노란 도장. 중국 순경·세관 관리</summary>
        ChineseOfficial = 1,

        /// <summary>러시아 철도용 — 푸른 도장. 철도 헌병·역무원 (하얼빈 미션부터)</summary>
        RussianRailway = 2
    }

    public static class JurisdictionInfo
    {
        public static string Name(Jurisdiction j) => j switch
        {
            Jurisdiction.JapanesePolice => "일본 경찰",
            Jurisdiction.ChineseOfficial => "중국 관헌",
            Jurisdiction.RussianRailway => "러시아 철도",
            _ => "?"
        };

        /// <summary>관할 색: 붉음 · 노랑 · 푸름 (검문소 머리 위, 관할 구역, 통행증 칸에 같은 색)</summary>
        public static Color Color(Jurisdiction j) => j switch
        {
            Jurisdiction.JapanesePolice => new Color(0.95f, 0.35f, 0.3f),
            Jurisdiction.ChineseOfficial => new Color(0.98f, 0.82f, 0.3f),
            Jurisdiction.RussianRailway => new Color(0.4f, 0.65f, 1f),
            _ => UnityEngine.Color.white
        };
    }
}
