using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 돌 던지기 (변장 요원). 던진 곳에서 소리가 나서, 소리가 닿는 거리 안의 적이 그곳을 확인하러 간다.
    /// 적을 길목에서 떼어 내거나, 등을 돌리게 할 때 쓴다. 변장은 풀리지 않는다.
    /// range = 던질 수 있는 거리
    /// </summary>
    public class StoneAbility : HeroAbility
    {
        [SerializeField, Tooltip("소리가 들리는 거리(m)")]
        float noiseRadius = 7f;

        [SerializeField, Tooltip("돌이 날아가는 시간(초)")]
        float flightSeconds = 0.6f;

        public override string ToolName => "돌멩이";
        protected override int DefaultCharges => 5; // 돌무더기에서 다시 채운다
        public override string ExecuteAnim => AnimNames.Throw;

        protected override void OnExecute(AbilityTarget target)
        {
            Vector3 from = transform.position + Vector3.up * 0.8f;
            StoneProjectile.Launch(from, target.Point, flightSeconds, noiseRadius);
        }
    }
}
