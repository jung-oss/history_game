namespace HistoryGame.Enemies
{
    /// <summary>몸수색이 어떻게 끝났나</summary>
    public enum FriskResult
    {
        Clean = 1,       // 아무것도 나오지 않음 → 경비는 돌아간다
        Found = 2,       // 수상한 물건이 나옴 (암호문+격자판, 밀정 수첩) → 의심 최대 (BodySearch)
        Fled = 3,        // 검사 중 달아남 → 경보 / 다가가는 동안 멀어짐 → 수색
        Interrupted = 4, // 경비가 다른 일로 끊김 (기절, 다른 경보 등)
    }
}
