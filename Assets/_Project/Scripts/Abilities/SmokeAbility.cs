using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 연막 (침투 요원). 던진 곳에 연기를 피워 그 너머와 안쪽을 적이 보지 못하게 한다.
    /// range = 던질 수 있는 거리, duration = 연기가 남는 시간(초)
    /// </summary>
    public class SmokeAbility : HeroAbility
    {
        [SerializeField, Tooltip("연기 반지름(m)")]
        float radius = 3f;

        public override string ToolName => "연막 뭉치";
        protected override int DefaultCharges => 3;
        public override string ExecuteAnim => AnimNames.Throw;

        protected override void OnExecute(AbilityTarget target)
        {
            SmokeCloud.Spawn(target.Point, radius, data.duration);
        }
    }
}
