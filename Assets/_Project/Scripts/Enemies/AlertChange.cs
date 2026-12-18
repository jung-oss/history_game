using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Enemies
{
    /// <summary>
    /// 적의 경계 단계가 바뀐 순간의 정보. EnemyController.AlertChanged 신호에 실려 간다.
    /// ⑤(경보 화면 가장자리·사이렌), ③(호루라기), ④(경보 음악)가 듣는다. 판정에는 쓰지 않는다.
    /// </summary>
    public readonly struct AlertChange
    {
        /// <summary>단계가 바뀐 적</summary>
        public readonly EnemyController Enemy;

        /// <summary>바뀌기 전 단계</summary>
        public readonly AlertState Previous;

        /// <summary>바뀐 단계</summary>
        public readonly AlertState State;

        /// <summary>그 적이 서 있는 곳 (발견한 적의 위치. 호루라기를 부는 자리)</summary>
        public readonly Vector3 EnemyPosition;

        /// <summary>적이 알아챈 요원. 없으면 null (돌 소리를 듣고 수색하는 경우 등)</summary>
        public readonly Unit SpottedUnit;

        /// <summary>적이 확인하러 가거나 쫓는 곳 (마지막으로 본 곳·소리 난 곳)</summary>
        public readonly Vector3 TargetPosition;

        public AlertChange(EnemyController enemy, AlertState previous, AlertState state,
            Vector3 enemyPosition, Unit spottedUnit, Vector3 targetPosition)
        {
            Enemy = enemy;
            Previous = previous;
            State = state;
            EnemyPosition = enemyPosition;
            SpottedUnit = spottedUnit;
            TargetPosition = targetPosition;
        }

        /// <summary>발견된 요원의 주인 플레이어. 0 = 1P, 1 = 2P, 없으면 -1</summary>
        public int SpottedOwner => SpottedUnit != null ? SpottedUnit.OwnerIndex : -1;

        /// <summary>이번에 경보가 새로 시작됐는가</summary>
        public bool AlarmStarted => State == AlertState.Alarm && Previous != AlertState.Alarm;

        /// <summary>이번에 경보가 풀렸는가</summary>
        public bool AlarmEnded => Previous == AlertState.Alarm && State != AlertState.Alarm;
    }
}
