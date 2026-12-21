using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 역사 장치(결정 기록 2026-12-18)의 수치: A 감시 카드, B 나눠 든 암호, C 접선 표지.
    /// 코드는 이 값만 읽는다. 값을 바꿀 때는 에셋을 고친다.
    ///
    /// 에셋 만들기 (선택): Project 창 Assets/_Project/Resources 폴더에서 오른쪽 클릭 →
    ///   Create → HistoryGame → Spycraft Rules, 이름을 "SpycraftRules"로.
    ///   에셋이 없으면 아래 기본값(결정 기록의 값)으로 돈다.
    /// 미션마다 다르게 쓰려면(하얼빈부터 사진 칸·효과 켜기) ⑤가 미션을 열 때 Current에 그 미션의 에셋을 넣는다.
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Spycraft Rules", fileName = "SpycraftRules")]
    public class SpycraftRules : ScriptableObject
    {
        // ───────── A 감시 카드 ─────────

        [Header("A 감시 카드 — 칸이 차는 조건")]
        [Tooltip("인상착의: 이 단계 이상(수색·경보)인 적에게 이 시간(초)을 넘게 계속 보이면 찬다")]
        public float appearanceSeconds = 3f;

        [Tooltip("인상착의 칸을 채우는 적의 최소 경계 단계")]
        public AlertState appearanceMinState = AlertState.Search;

        [Tooltip("사진 칸을 쓰는가 (MVP 끔, 하얼빈부터 켬)")]
        public bool photoSlotEnabled;

        [Tooltip("사진: 한 미션에서 이 번째로 붙잡히면 찬다")]
        public int photoCaptureCount = 2;

        [Header("A 감시 카드 — 효과 (MVP 끔, 하얼빈부터 켬)")]
        [Tooltip("칸이 찼을 때 효과를 적용하는가. 끄면 칸이 차는 신호만 나간다")]
        public bool effectsEnabled;

        [Tooltip("인상착의: 신분 간파 적(밀정·형사)의 의심 오르는 속도 배율")]
        public float spySuspicionMultiplier = 1.2f;

        [Tooltip("변장: 기록된 변장을 다시 쓰면, 변장 보정(−5%p) 대신 이 값(%p)을 더한다")]
        public float reusedDisguiseRisk = 5f;

        [Tooltip("가명: 위조 서류 발각 확률에 더하는 값(%p)")]
        public float aliasRisk = 5f;

        [Tooltip("사진: 밀정이 보는 검문에 더하는 값(%p)")]
        public float photoSpyRisk = 10f;

        [Tooltip("사진: 일반 검문에 더하는 값(%p)")]
        public float photoGeneralRisk = 5f;

        [Tooltip("감시 카드 보정 합계의 최대(%p). 전체 상한 80%는 위조 통행증 쪽에서 그대로 지킨다")]
        public float maxSurveillanceRisk = 20f;

        // ───────── B 나눠 든 암호 ─────────

        [Header("B 나눠 든 암호")]
        [Tooltip("두 요원이 이 거리(m) 안에 붙어 서면 \"맞춰 보기\"를 할 수 있다")]
        public float cipherMatchDistance = 2.5f;

        // ───────── 몸수색 (결정 기록 12-18 ② 확인 요청 답) ─────────

        [Header("몸수색 — 의심한 경비가 다가와 검사")]
        [Tooltip("검사하는 시간(초). 그동안 달아나면 경보")]
        public float friskSeconds = 3f;

        [Tooltip("경비가 이 거리(m)까지 다가오면 검사를 시작한다")]
        public float friskReachDistance = 1.5f;

        [Tooltip("검사 중 요원이 이 거리(m) 넘게 움직이면 달아난 것으로 본다 → 경보")]
        public float friskFleeDistance = 1.5f;

        [Tooltip("다가오는 동안 요원이 이 거리(m) 넘게 멀어지면 몸수색을 그만두고 수색한다")]
        public float friskGiveUpDistance = 15f;

        [Tooltip("같은 경비가 같은 요원을 다시 몸수색하기까지(초)")]
        public float friskCooldownSeconds = 30f;

        [Tooltip("변장한 요원만 몸수색하는가 (끄면 의심받은 요원 누구나. 변장 안 한 침투 요원은 의심이 오르면 경보로 간다)")]
        public bool friskOnlyDisguised = true;

        [Tooltip("검문소에서 통행증을 내고 지날 때도 몸수색하는가")]
        public bool friskAtCheckpoint = true;

        // ───────── C 접선 표지 ─────────

        [Header("C 접선 표지 — 암구호 (문안은 ① 기획이 보낼 때까지 임시 글)")]
        public string[] passphrases =
        {
            "(임시) 암구호 1",
            "(임시) 암구호 2",
            "(임시) 암구호 3",
        };

        [Tooltip("맞는 암구호의 번호 (0부터)")]
        public int correctPassphrase;

        [Header("C 접선 표지 — 판정")]
        [Tooltip("연락원 후보에게 이 거리(m) 안에 들어오면 말을 걸 수 있다")]
        public float talkRadius = 2.5f;

        [Tooltip("틀린 암구호를 들은 후보(진짜든 밀정이든)는 \"무슨 말이오?\" 하고 이 시간(초) 동안 자리를 뜬다")]
        public float wrongPassphraseAwaySeconds = 30f;

        [Tooltip("틀린 암구호를 듣고 \"무슨 말이오?\" 어깨를 으쓱한 뒤 자리를 뜨기까지(초). ③의 어깨 으쓱 동작(HG@Puzzled) 길이와 맞춘다. 그동안은 다시 말을 걸 수 없다")]
        public float puzzledShrugSeconds = 1.2f;

        [Tooltip("밀정이 맞는 암구호를 듣고 머뭇거리는 시간(초). ③의 머뭇거림 동작 길이와 맞춘다")]
        public float hesitationSeconds = 1.5f;

        [Tooltip("밀정에게 전달물을 넘기려 하면, 이 거리(m) 안의 적이 경보")]
        public float spyAlarmRadius = 25f;

        [Tooltip("그때 진짜 연락원이 숨었다가 다른 자리에 다시 나타나기까지(초)")]
        public float reappearSeconds = 30f;

        [Header("C 접선 표지 — 엿듣기 단서")]
        [Tooltip("엿듣는 자리에서 이 시간(초) 동안 가만히 있으면 암구호를 안다")]
        public float overhearSeconds = 4f;

        [Tooltip("엿듣는 자리의 반지름(m)")]
        public float overhearRadius = 3f;

        // ───────── 지금 쓰는 규칙 ─────────

        static SpycraftRules current;

        /// <summary>지금 미션의 규칙. Resources/SpycraftRules 에셋, 없으면 기본값</summary>
        public static SpycraftRules Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<SpycraftRules>("SpycraftRules");
                    if (current == null)
                    {
                        current = CreateInstance<SpycraftRules>();
                        current.name = "SpycraftRules (기본값)";
                    }
                }
                return current;
            }
            set => current = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        /// <summary>암구호 글 (번호가 범위를 벗어나면 빈 글)</summary>
        public string Passphrase(int index) =>
            passphrases != null && index >= 0 && index < passphrases.Length ? passphrases[index] : "";
    }
}
