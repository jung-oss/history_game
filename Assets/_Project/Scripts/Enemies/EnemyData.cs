using HistoryGame.Interactables;
using UnityEngine;

namespace HistoryGame.Enemies
{
    /// <summary>
    /// 적 종류별 수치. 코드 수정 없이 Inspector에서 조정한다.
    /// 만들기: Project 창 오른쪽 클릭 → Create → HistoryGame → Enemy Data
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Enemy Data", fileName = "Enemy_")]
    public class EnemyData : ScriptableObject
    {
        public string displayName = "순사";

        [Header("시야")]
        [Tooltip("가까운 시야(진한 부분) 거리(m). 이 안에서는 빨리 발견한다")]
        public float nearDistance = 6f;

        [Tooltip("먼 시야(옅은 부분) 끝 거리(m)")]
        public float farDistance = 12f;

        [Range(10f, 360f), Tooltip("시야 각도(도). 360 = 둘레 전부 (경비견 등 — 반경은 짧게)")]
        public float viewAngle = 90f;

        [Tooltip("눈 높이(m). 이 높이에서 가림 여부를 검사한다")]
        public float eyeHeight = 1.6f;

        [Header("발견 속도")]
        [Tooltip("가까운 시야에 계속 보일 때 경보까지 걸리는 시간(초)")]
        public float nearDetectSeconds = 0.6f;

        [Tooltip("먼 시야에 계속 보일 때 경보까지 걸리는 시간(초)")]
        public float farDetectSeconds = 2.5f;

        [Tooltip("안 보일 때 1초마다 줄어드는 경계도 (0~1)")]
        public float awarenessDecayPerSecond = 0.25f;

        [Header("이동")]
        public float patrolSpeed = 2f;
        public float investigateSpeed = 3f;
        public float chaseSpeed = 4.5f;

        [Tooltip("제자리에서 돌아보는 속도(도/초)")]
        public float turnSpeed = 240f;

        [Header("의심·수색·경보")]
        [Tooltip("의심 중 대상이 이 시간(초) 동안 안 보이면 수색으로 넘어간다")]
        public float suspiciousGiveUpSeconds = 1.2f;

        [Tooltip("마지막으로 본 곳에 도착한 뒤 둘러보는 시간(초)")]
        public float searchSeconds = 6f;

        [Tooltip("경보 중 대상을 이 시간(초) 동안 못 보면 수색으로 넘어간다")]
        public float alarmLoseSightSeconds = 4f;

        [Tooltip("경보 중 대상에게 이 거리(m)까지 다가가면 붙잡는다")]
        public float captureDistance = 1.3f;

        [Tooltip("기절에서 깨어난 뒤의 경계도 (0~1)")]
        public float awarenessAfterWaking = 0.6f;

        [Header("특수")]
        [Tooltip("변장을 알아보는가 (밀정)")]
        public bool seesThroughDisguise;

        [Tooltip("이 적이 가진 통행증의 관할 (포박 후 뒤지면 이 관할의 진짜 통행증이 나온다)")]
        public Jurisdiction jurisdiction = Jurisdiction.JapanesePolice;

        [Tooltip("동물인가 (경비견 등). 해치지 않는다: 기절·포박·업기·말 걸기 대상이 아니고 요원을 붙잡지도 않는다 (적 유닛 문서 1절)")]
        public bool isAnimal;

        [Header("짖기 (동물만)")]
        [Tooltip("짖는 소리가 들리는 반지름(m). 이 안의 사람 경비가 개가 요원을 본 곳을 살피러 온다. 벽은 소리를 막지 않는다")]
        public float barkRadius = 12f;

        [Tooltip("요원이 계속 보이는 동안 다시 짖는 간격(초)")]
        public float barkInterval = 3f;

        [Range(0f, 1f), Tooltip("짖는 소리를 들은 경비의 경계도 (0~1). 1이면 바로 경보")]
        public float barkAwareness = 0.5f;
    }
}
