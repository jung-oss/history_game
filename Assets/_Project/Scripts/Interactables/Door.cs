using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 문. 잠겨 있으면 길과 시야를 막는다. 자물쇠 따기로 열면 지나갈 수 있다.
    /// 벽과 구분되도록 갈색으로 칠하고, 머리 위에 "잠긴 문"을 표시한다(HeroHud).
    /// NavMesh를 구운 뒤에 놓는다 (문 자리에도 길이 있어야 열었을 때 지나갈 수 있음).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Door : MonoBehaviour
    {
        static readonly List<Door> all = new();

        /// <summary>현재 씬의 모든 문</summary>
        public static IReadOnlyList<Door> All => all;

        [SerializeField] bool locked = true;
        [SerializeField] Color lockedColor = new(0.55f, 0.33f, 0.15f);

        NavMeshObstacle obstacle;
        Collider blocker;
        Renderer body;

        public bool IsLocked => locked;
        public bool IsOpen { get; private set; }

        void Awake()
        {
            blocker = GetComponent<Collider>();
            body = GetComponent<Renderer>();
            if (body != null)
                body.material.color = lockedColor;

            obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle == null)
                obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = Vector3.one; // 오브젝트 Scale을 따른다
            obstacle.carving = true;

            if (!locked)
                Open();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public void Unlock()
        {
            locked = false;
            Open();
        }

        public void Open()
        {
            if (IsOpen)
                return;

            IsOpen = true;
            obstacle.enabled = false;
            blocker.enabled = false;
            if (body != null)
                body.enabled = false;
        }
    }
}
