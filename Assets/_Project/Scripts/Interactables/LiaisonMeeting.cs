using System;
using System.Collections;
using HistoryGame.Enemies;
using HistoryGame.Units;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 신의주 접선 (역사 장치 C, 결정 기록 2026-12-18). 연락원 후보 둘 가운데 누가 진짜인지 정하고,
    /// 밀정에게 전달물을 넘기려 했을 때의 결과(경보, 진짜 연락원 숨기·다시 나타나기)를 맡는다.
    ///
    /// ④가 맵 빌더에서: 접선 자리에 이 컴포넌트를 둔 오브젝트, 후보 둘(LiaisonCandidate), 다시 나타날 자리들을 만든다.
    /// 누가 진짜인지는 미션을 처음 열 때 정하고, 같은 게임 동안 다시 불러와도 바뀌지 않는다(SessionSeed).
    /// 수치는 SpycraftRules (spyAlarmRadius, reappearSeconds).
    /// </summary>
    public class LiaisonMeeting : MonoBehaviour
    {
        /// <summary>밀정에게 전달물을 넘기려 했을 때 (영웅, 밀정) — 경보가 울린 뒤에 나간다</summary>
        public static event Action<Hero, LiaisonCandidate> SpyHandoverAttempted;

        /// <summary>틀린 암구호를 들은 후보가 자리를 떴을 때 (후보, 돌아오기까지 초)</summary>
        public static event Action<LiaisonCandidate, float> CandidateSteppedAway;

        /// <summary>자리를 떴던 후보가 같은 자리로 돌아왔을 때</summary>
        public static event Action<LiaisonCandidate> CandidateReturned;

        /// <summary>진짜 연락원이 숨었을 때 (연락원, 다시 나타나기까지 초)</summary>
        public static event Action<LiaisonCandidate, float> GenuineHid;

        /// <summary>진짜 연락원이 다른 자리에 다시 나타났을 때 (연락원, 위치)</summary>
        public static event Action<LiaisonCandidate, Vector3> GenuineReappeared;

        [SerializeField, Tooltip("연락원 후보 둘 (진짜 1 · 밀정 1)")]
        LiaisonCandidate[] candidates;

        [SerializeField, Tooltip("진짜 연락원이 숨었다가 다시 나타날 자리들 (차례로 쓴다). 비우면 같은 자리")]
        Transform[] reappearPoints;

        int nextPoint;

        public LiaisonCandidate Genuine { get; private set; }

        void Awake()
        {
            if (candidates == null || candidates.Length == 0)
            {
                Debug.LogWarning($"{name}: 연락원 후보가 없습니다", this);
                return;
            }

            string key = SceneManager.GetActiveScene().name + "/" + name;
            int genuineIndex = SessionSeed.Get(key) % candidates.Length;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (candidates[i] == null)
                    continue;
                bool genuine = i == genuineIndex;
                candidates[i].Setup(this, genuine);
                if (genuine)
                    Genuine = candidates[i];
            }
        }

        internal void OnSpyHandover(Hero hero, LiaisonCandidate spy)
        {
            var rules = SpycraftRules.Current;
            Hero.Announce(hero.Unit, $"{spy.DisplayName}: 밀정이었다! 호루라기 소리 — 경보");

            // 근처 적 모두 경보 (발견한 적·발견된 요원은 AlertChanged 신호에 실린다)
            Vector3 here = spy.transform.position;
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.IsConscious)
                    continue;
                Vector3 d = e.transform.position - here;
                d.y = 0f;
                if (d.magnitude <= rules.spyAlarmRadius)
                    e.RaiseAlarm(hero.Unit);
            }
            SpyHandoverAttempted?.Invoke(hero, spy);

            if (Genuine != null && !Genuine.Received)
                StartCoroutine(HideGenuine(rules.reappearSeconds));
        }

        /// <summary>틀린 암구호를 들은 후보가 잠시 자리를 뜬다 (LiaisonCandidate가 부른다). 같은 자리로 돌아온다</summary>
        internal void StepAway(LiaisonCandidate candidate, float seconds)
        {
            if (candidate == null || !candidate.gameObject.activeSelf || candidate.Leaving)
                return;
            StartCoroutine(StepAwayRoutine(candidate, seconds));
        }

        IEnumerator StepAwayRoutine(LiaisonCandidate candidate, float seconds)
        {
            // 어깨 으쓱(③ HG@Puzzled)이 다 보인 뒤에 자리를 뜬다. 그동안은 말을 걸 수 없다
            candidate.Leaving = true;
            float shrug = SpycraftRules.Current.puzzledShrugSeconds;
            if (shrug > 0f)
                yield return new WaitForSeconds(shrug);
            if (candidate == null)
                yield break;

            candidate.gameObject.SetActive(false);
            CandidateSteppedAway?.Invoke(candidate, seconds);
            yield return new WaitForSeconds(seconds);
            if (candidate == null)
                yield break;
            candidate.Leaving = false;
            if (!candidate.Received)
            {
                candidate.gameObject.SetActive(true);
                CandidateReturned?.Invoke(candidate);
            }
        }

        IEnumerator HideGenuine(float seconds)
        {
            var genuine = Genuine;
            genuine.gameObject.SetActive(false);
            GenuineHid?.Invoke(genuine, seconds);

            yield return new WaitForSeconds(seconds);

            if (reappearPoints != null && reappearPoints.Length > 0)
            {
                var p = reappearPoints[nextPoint % reappearPoints.Length];
                nextPoint++;
                if (p != null)
                    genuine.transform.SetPositionAndRotation(p.position, p.rotation);
            }
            genuine.gameObject.SetActive(true);
            GenuineReappeared?.Invoke(genuine, genuine.transform.position);
        }
    }
}
