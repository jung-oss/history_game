using System;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 신의주 접선 자리의 연락원 후보 한 사람 (역사 장치 C). 둘 가운데 하나는 진짜, 하나는 밀정이다.
    /// 누가 진짜인지는 LiaisonMeeting이 미션을 열 때 정한다. 둘 다 가상 인물.
    ///
    /// 흐름 (화면의 고르기·단추는 ⑤가 그린다):
    ///  1. 영웅이 talkRadius 안에 들어오면 ReachChanged(영웅, 이 사람, true) → ⑤가 암구호 3개를 보여 준다
    ///  2. 고르면 ⑤가 Speak(영웅, 번호) → Spoke(…, 반응) (결정 기록 12-18 고침)
    ///     - 맞는 암구호: 진짜는 답례(Countersign), 밀정은 머뭇거림(Hesitant + Hesitated 신호, ③ 동작)
    ///     - 틀린 암구호: 둘 다 똑같이 "무슨 말이오?"(Puzzled) — 구분할 수 없고, 그 후보는 30초 동안 자리를 뜬다
    ///  3. 전달물을 넘기기로 하면 ⑤가 HandOver(영웅)
    ///     - 진짜 + 맞는 암구호를 들었음 → 문서 전달 (Contact.DocumentsDelivered, 미션 성공은 ④가 판정)
    ///     - 진짜 + 아직 못 들음 → 받지 않는다 (벌 없음)
    ///     - 밀정 → 근처 적 경보 + 진짜 연락원이 숨었다가 다른 자리에 다시 나타난다 (미션 실패 아님)
    /// Play 중 Inspector 오른쪽 위 ⋮ 메뉴의 "시험:" 항목으로 화면 없이 시험할 수 있다.
    /// </summary>
    public class LiaisonCandidate : MonoBehaviour
    {
        /// <summary>영웅이 말을 걸 수 있는 거리에 들어오거나 나갔을 때 (영웅, 후보, 들어왔나)</summary>
        public static event Action<Hero, LiaisonCandidate, bool> ReachChanged;

        /// <summary>암구호에 반응했을 때 (영웅, 후보, 고른 암구호 번호, 반응)</summary>
        public static event Action<Hero, LiaisonCandidate, int, LiaisonReply> Spoke;

        /// <summary>밀정이 맞는 암구호를 듣고 머뭇거릴 때 (후보, 시간 초) → ③ 머뭇거림 동작</summary>
        public static event Action<LiaisonCandidate, float> Hesitated;

        /// <summary>진짜 연락원이 전달물을 받지 않았을 때 (영웅, 후보) — 아직 맞는 암구호를 못 들음</summary>
        public static event Action<Hero, LiaisonCandidate> Refused;

        [SerializeField, Tooltip("화면에 보일 이름 (가상 인물. 예: 장사꾼 차림의 사내)")]
        string displayName = "연락원 후보";

        LiaisonMeeting meeting;
        Hero inReach;

        public string DisplayName => displayName;

        /// <summary>진짜 연락원인가 (LiaisonMeeting이 정함). 플레이어 쪽 화면에 그대로 보여 주지 않는다</summary>
        public bool IsGenuine { get; private set; }

        /// <summary>진짜 연락원이 맞는 암구호를 들었는가</summary>
        public bool Trusts { get; private set; }

        /// <summary>밀정이 들통나 더는 말을 걸 수 없는가</summary>
        public bool Exposed { get; private set; }

        /// <summary>문서를 받았는가 (진짜만)</summary>
        public bool Received { get; private set; }

        /// <summary>틀린 암구호를 듣고 자리를 뜨는 중 (어깨 으쓱 ~ 돌아올 때까지). 이 동안은 말 걸기·넘기기 안 됨</summary>
        public bool Leaving { get; internal set; }

        internal void Setup(LiaisonMeeting owner, bool genuine)
        {
            meeting = owner;
            IsGenuine = genuine;
        }

        void Update()
        {
            var nearest = Exposed || Received || Leaving ? null : NearestHero();
            if (nearest == inReach)
                return;
            if (inReach != null)
                ReachChanged?.Invoke(inReach, this, false);
            inReach = nearest;
            if (inReach != null)
                ReachChanged?.Invoke(inReach, this, true);
        }

        void OnDisable()
        {
            if (inReach != null)
                ReachChanged?.Invoke(inReach, this, false);
            inReach = null;
        }

        Hero NearestHero()
        {
            float radius = SpycraftRules.Current.talkRadius;
            Hero best = null;
            float bestDist = float.MaxValue;
            foreach (var unit in Unit.All)
            {
                if (unit.IsCaptured)
                    continue;
                var hero = unit.GetComponent<Hero>();
                if (hero == null)
                    continue;
                Vector3 d = unit.transform.position - transform.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist <= radius && dist < bestDist)
                {
                    bestDist = dist;
                    best = hero;
                }
            }
            return best;
        }

        /// <summary>이 영웅이 지금 말을 걸 수 있는가</summary>
        public bool CanTalk(Hero hero) => hero != null && hero == inReach && !Exposed && !Received && !Leaving;

        /// <summary>암구호로 말을 건다 (⑤가 부른다). 반응을 돌려준다</summary>
        public LiaisonReply Speak(Hero hero, int passphraseIndex)
        {
            var rules = SpycraftRules.Current;
            LiaisonReply reply;
            if (passphraseIndex != rules.correctPassphrase)
            {
                // 틀린 암구호: 진짜든 밀정이든 똑같이 반응하고 잠시 자리를 뜬다 (구분할 수 없게)
                reply = LiaisonReply.Puzzled;
                Hero.Announce(hero.Unit, $"{displayName}: \"무슨 말이오?\" — 고개를 젓고 자리를 뜬다");
            }
            else if (IsGenuine)
            {
                reply = LiaisonReply.Countersign;
                Trusts = true;
                Hero.Announce(hero.Unit, $"{displayName}: 정해진 답례를 한다 — 동지다");
            }
            else
            {
                reply = LiaisonReply.Hesitant;
                Hesitated?.Invoke(this, rules.hesitationSeconds);
                Hero.Announce(hero.Unit, $"{displayName}: …잠깐 머뭇거리더니 얼버무린다");
            }
            Spoke?.Invoke(hero, this, passphraseIndex, reply);

            if (reply == LiaisonReply.Puzzled && meeting != null)
                meeting.StepAway(this, rules.wrongPassphraseAwaySeconds);
            return reply;
        }

        /// <summary>전달물을 넘기려 한다 (⑤가 부른다). 넘겼으면 true</summary>
        public bool HandOver(Hero hero)
        {
            if (hero == null || !hero.Unit.CarriesDocuments || Exposed || Received || Leaving)
                return false;

            if (meeting == null)
            {
                Debug.LogWarning($"{name}: LiaisonMeeting에 들어 있지 않은 연락원 후보입니다", this);
                return false;
            }

            if (!IsGenuine)
            {
                Exposed = true;
                meeting.OnSpyHandover(hero, this);
                return false;
            }

            if (!Trusts)
            {
                Refused?.Invoke(hero, this);
                Hero.Announce(hero.Unit, $"{displayName}: 받지 않는다 — 암구호가 맞지 않았다");
                return false;
            }

            Received = true;
            hero.Unit.CarriesDocuments = false;
            Contact.NotifyDelivered(hero.Unit);
            return true;
        }

        // ───────── 시험용 (Play 중 Inspector ⋮ 메뉴) ─────────

        Hero TestHero() => inReach != null ? inReach : NearestHeroAnywhere();

        static Hero NearestHeroAnywhere()
        {
            foreach (var u in Unit.All)
            {
                var h = u.GetComponent<Hero>();
                if (h != null)
                    return h;
            }
            return null;
        }

        [ContextMenu("시험: 맞는 암구호로 말 걸기")]
        void TestSpeakCorrect()
        {
            var h = TestHero();
            if (h != null)
                Speak(h, SpycraftRules.Current.correctPassphrase);
        }

        [ContextMenu("시험: 틀린 암구호로 말 걸기")]
        void TestSpeakWrong()
        {
            var h = TestHero();
            if (h != null)
                Speak(h, (SpycraftRules.Current.correctPassphrase + 1) % 3);
        }

        [ContextMenu("시험: 전달물 넘기기")]
        void TestHandOver() => HandOver(TestHero());
    }
}
