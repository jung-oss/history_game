using HistoryGame.Enemies;
using HistoryGame.Interactables;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>능력을 쓸 대상: 지점, 적, 문 중 하나</summary>
    public struct AbilityTarget
    {
        public Vector3 Point;
        public EnemyController Enemy;
        public Door Door;
        public Checkpoint Checkpoint;

        public static AbilityTarget AtPoint(Vector3 point) => new() { Point = point };
        public static AbilityTarget OnEnemy(EnemyController enemy) => new() { Enemy = enemy };
        public static AbilityTarget OnDoor(Door door) => new() { Door = door };
        public static AbilityTarget OnCheckpoint(Checkpoint checkpoint) => new() { Checkpoint = checkpoint };

        /// <summary>대상의 현재 위치 (움직이는 적도 따라간다)</summary>
        public Vector3 Position
        {
            get
            {
                if (Enemy != null) return Enemy.transform.position;
                if (Door != null) return Door.transform.position;
                if (Checkpoint != null) return Checkpoint.transform.position;
                return Point;
            }
        }
    }
}
