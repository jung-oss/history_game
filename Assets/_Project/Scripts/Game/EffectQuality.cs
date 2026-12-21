namespace HistoryGame.Game
{
    /// <summary>
    /// 효과 품질 (⑤ 설정). 효과를 만드는 갈래(③ 유닛 효과, ④ 환경 효과)는 이 값을 따른다.
    /// 숫자는 settings.json에 저장되므로 바꾸지 않는다. 새 단계는 끝에만 더한다.
    /// </summary>
    public enum EffectQuality
    {
        /// <summary>입자 수를 줄인다</summary>
        Low = 0,

        /// <summary>기본</summary>
        Normal = 1,

        /// <summary>입자를 더 많이 (사양이 넉넉한 컴퓨터)</summary>
        High = 2
    }
}
