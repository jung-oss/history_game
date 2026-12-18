namespace HistoryGame.Missions
{
    /// <summary>
    /// 미션이 끝난 이유 (④ → ⑤ 연결, 연결 규칙 4절).
    /// 숫자로 저장될 수 있으므로 한 번 정한 번호는 바꾸지 않는다. 새 이유는 끝에만 더한다.
    /// </summary>
    public enum MissionEndReason
    {
        Delivered = 0,          // 성공: 목표를 다 이룸 (MVP: 연락원에게 문서 전달)
        HeroNotRescued = 1,     // 실패: 붙잡힌 요원을 제때 구출하지 못함
        AllHeroesCaptured = 2,  // 실패: 모든 요원이 붙잡힘
    }
}
