namespace HistoryGame.Missions
{
    /// <summary>
    /// "미션이 끝났다" 신호의 내용 (④ → ⑤, 연결 규칙 4절).
    /// ④는 이 신호만 낸다. 저장·결과 화면·다음 미션으로 넘기기는 ⑤가 이 값만 보고 한다.
    /// </summary>
    public readonly struct MissionEnd
    {
        /// <summary>성공이면 true</summary>
        public readonly bool Success;
        /// <summary>끝난 이유</summary>
        public readonly MissionEndReason Reason;
        /// <summary>화면에 그대로 보여 줄 수 있는 한 줄 (예: "모든 요원이 붙잡혔습니다.")</summary>
        public readonly string ReasonText;
        /// <summary>이 미션의 씬 이름 (⑤ 캠페인 데이터의 씬 이름과 같다)</summary>
        public readonly string SceneName;

        // 결과 통계 (작전 시작부터 끝까지)
        public readonly float ElapsedSeconds;
        public readonly int Alarms;
        public readonly int Knockouts;
        public readonly int Captures;
        public readonly bool SpyNotebookTaken;

        public MissionEnd(bool success, MissionEndReason reason, string reasonText, string sceneName,
            float elapsedSeconds, int alarms, int knockouts, int captures, bool spyNotebookTaken)
        {
            Success = success;
            Reason = reason;
            ReasonText = reasonText;
            SceneName = sceneName;
            ElapsedSeconds = elapsedSeconds;
            Alarms = alarms;
            Knockouts = knockouts;
            Captures = captures;
            SpyNotebookTaken = spyNotebookTaken;
        }

        public override string ToString() =>
            $"{(Success ? "성공" : "실패")} ({Reason}) {ReasonText} — {SceneName}, {ElapsedSeconds:0}초, " +
            $"경보 {Alarms} · 기절 {Knockouts} · 붙잡힘 {Captures} · 수첩 {(SpyNotebookTaken ? "O" : "X")}";
    }
}
