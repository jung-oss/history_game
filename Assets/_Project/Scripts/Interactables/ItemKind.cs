namespace HistoryGame.Interactables
{
    /// <summary>맵에서 줍는 물건 종류 (ItemPickup). 숫자로 저장되니 번호를 바꾸지 않고, 새 종류는 끝에 더한다.</summary>
    public enum ItemKind
    {
        DogFood = 1,    // 개 먹이 (소지품, 개수)
        RealPass = 2,   // 진짜 통행증 (소지품, 관할을 고름)
        CipherGrid = 3, // 격자판 — 암호문 풀이표 (소지품)
    }
}
