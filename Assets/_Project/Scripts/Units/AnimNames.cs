namespace HistoryGame.Units
{
    /// <summary>시전(채널링) 동안 반복하는 몸동작. Animator의 int 파라미터 "Channel" 값과 같다.</summary>
    public enum ChannelAnim
    {
        None = 0,
        KneelWork = 1,   // 무릎 꿇고 손 작업: 포박, 구출, 뒤지기, 적이 동료 풀기
        Lockpick = 2,    // 허리 숙여 손 작업: 자물쇠 따기, 열쇠로 열기
        Talk = 3,        // 말하기: 검문소에서 통행증 보이며 대화
        Frisk = 4,       // 몸수색 하는 경비: 두 손으로 더듬어 내려감 (EnemyController.IsFrisking)
        Frisked = 5,     // 몸수색 받는 요원: 두 손 들고 서 있기 (FriskStarted ~ FriskEnded)
        Boost = 6,       // 받쳐 올리기 — 받쳐 주는 쪽: 한쪽 무릎 꿇고 두 손 깍지(발판), 반복
        RopeThrow = 7,   // 밧줄 던져 걸기: 머리 위로 돌려 던지고 두 번 당김 (2초 한 번)
    }

    /// <summary>쓰러진 상태. Animator의 int 파라미터 "Knocked" 값과 같다 (적).</summary>
    public enum KnockedAnim
    {
        None = 0,
        Unconscious = 1,
        TiedUp = 2,
        Carried = 3,
    }

    /// <summary>경계 상태 몸짓. Animator의 int 파라미터 "Alert" 값과 같다 (지금은 동물만 씀).</summary>
    public enum AlertAnim
    {
        None = 0,
        Sniff = 1,   // 의심·수색: 냄새 맡기
        Bark = 2,    // 경보: 짖기 (멈춰 있을 때)
    }

    /// <summary>Animator 파라미터·트리거 이름 (CharacterAnimationSetup이 같은 이름으로 컨트롤러를 만든다)</summary>
    public static class AnimNames
    {
        // 값
        public const string MoveSpeed = "MoveSpeed";   // float, m/s
        public const string Crouch = "Crouch";         // bool
        public const string Captured = "Captured";     // bool (영웅이 붙잡힘)
        public const string Channel = "Channel";       // int (ChannelAnim)
        public const string Knocked = "Knocked";       // int (KnockedAnim)
        public const string Traverse = "Traverse";     // int (TraversalKind) — 이동 지점을 지나는 동안 (사람)
        public const string Alert = "Alert";           // int (AlertAnim) — 동물 컨트롤러에만 있음

        // 한 번 나오는 동작 (트리거)
        public const string Throw = "Throw";           // 돌·연막
        public const string Strike = "Strike";         // 기절시키기
        public const string PickUp = "PickUp";         // 업기·내려놓기, 문서 줍기·은닉
        public const string Disguise = "Disguise";     // 변장
        public const string ShowPass = "ShowPass";     // 위조 통행증
        public const string Talk = "Talk";             // 시선 끌기
        public const string Hesitate = "Hesitate";     // 밀정 머뭇거림 (NPC, 1.5초)
        public const string LanternSweep = "LanternSweep"; // 철교 등불 보초 등불 들어 비추기 (적, 4초)
        public const string Countersign = "Countersign"; // 진짜 연락원 답례 (NPC, 1.2초)
        public const string Puzzled = "Puzzled";       // 틀린 암구호 "무슨 말이오?" 어깨 으쓱 (NPC, 1.2초)

        // 레이어
        public const string CarryLayer = "Carry";      // 업고 있을 때 상체 (가중치를 코드가 정함)
    }
}
