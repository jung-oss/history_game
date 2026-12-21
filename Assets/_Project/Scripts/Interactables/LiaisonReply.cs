namespace HistoryGame.Interactables
{
    /// <summary>연락원 후보가 암구호를 듣고 보인 반응</summary>
    public enum LiaisonReply
    {
        Countersign = 1, // 진짜 연락원 + 맞는 암구호: 정해진 답례를 한다 → 전달물을 넘길 수 있다
        Puzzled = 2,     // 틀린 암구호 (진짜든 밀정이든 똑같음): "무슨 말이오?" 하고 잠시 자리를 뜬다 — 구분할 수 없다
        Hesitant = 3,    // 밀정 + 맞는 암구호: 머뭇거린 뒤 얼버무린다
    }
}
