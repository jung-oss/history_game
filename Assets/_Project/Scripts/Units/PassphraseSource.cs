namespace HistoryGame.Units
{
    /// <summary>암구호를 어떻게 알았는가</summary>
    public enum PassphraseSource
    {
        CipherPuzzle = 1, // 암호문을 격자판으로 풀었다 (또는 퍼즐을 건너뛰었다)
        Overheard = 2,    // 엿듣기 단서
    }
}
