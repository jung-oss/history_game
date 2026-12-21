namespace HistoryGame.Units
{
    /// <summary>
    /// 감시 카드의 칸 (결정 기록 2026-12-18). 숫자로 저장될 수 있으니 번호를 바꾸지 않는다.
    /// </summary>
    public enum SurveillanceSlot
    {
        Appearance = 1, // 인상착의
        Disguise = 2,   // 변장 (그 변장 이름을 함께 기록)
        Alias = 3,      // 가명
        Photo = 4,      // 사진 (하얼빈부터)
    }
}
