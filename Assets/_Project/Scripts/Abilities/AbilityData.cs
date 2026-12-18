using UnityEngine;

namespace HistoryGame.Abilities
{
    public enum AbilityTargetType
    {
        Self,   // 대상 없이 바로
        Point,  // 땅의 한 지점
        Enemy,  // 적 한 명
        Door,       // 문
        Checkpoint  // 검문소
    }

    /// <summary>
    /// 능력 하나의 수치. 코드 수정 없이 Inspector에서 조정한다.
    /// 만들기: Project 창 오른쪽 클릭 → Create → HistoryGame → Ability Data
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Ability Data", fileName = "Ability_")]
    public class AbilityData : ScriptableObject
    {
        public string displayName = "능력";

        [TextArea] public string description;

        public AbilityTargetType targetType = AbilityTargetType.Self;

        [Tooltip("쓸 때 드는 기력")]
        public float energyCost = 10f;

        [Tooltip("다시 쓸 수 있을 때까지 시간(초)")]
        public float cooldown = 2f;

        [Tooltip("대상까지 이 거리(m) 안에 들어가야 쓴다. 멀면 걸어가서 쓴다")]
        public float range = 2f;

        [Tooltip("효과가 이어지는 시간(초). 능력마다 뜻이 다르다 (변장 시간, 기절 시간 등)")]
        public float duration = 5f;

        [Tooltip("시전 시간(초). 그동안 움직이면 취소된다. 0이면 즉시")]
        public float channelSeconds;

        [Tooltip("도구 개수 (미션 안에서 쓸 수 있는 총 횟수). 0 = 능력의 기본값, -1 = 무제한")]
        public int charges;
    }
}
