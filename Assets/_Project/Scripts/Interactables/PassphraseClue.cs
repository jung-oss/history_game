using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 엿듣기 단서 자리 (역사 장치 C). 영웅이 이 자리에 멈춰 서면 엿듣기가 시작되고,
    /// overhearSeconds 동안 움직이지 않으면 신의주 접선 암구호를 안다(Passphrase).
    /// 암호문을 못 풀었거나 격자판을 잃어도 막히지 않게 하는 길. ④가 신의주 쪽에 둔다.
    /// 수치는 SpycraftRules (overhearSeconds, overhearRadius).
    /// </summary>
    public class PassphraseClue : MonoBehaviour
    {
        [SerializeField, Tooltip("화면에 보일 이름 (예: 찻집 창가 대화)")]
        string displayName = "엿듣기";

        void Update()
        {
            if (Passphrase.Known)
                return;

            var rules = SpycraftRules.Current;
            foreach (var unit in Unit.All)
            {
                if (unit.IsCaptured || unit.IsMoving)
                    continue;
                var hero = unit.GetComponent<Hero>();
                if (hero == null || hero.IsChanneling)
                    continue;

                Vector3 d = unit.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > rules.overhearRadius)
                    continue;

                hero.BeginWork(displayName, rules.overhearSeconds, () =>
                {
                    Passphrase.Learn(PassphraseSource.Overheard);
                    Hero.Announce(unit, $"{displayName}: 접선 암구호를 엿들었다 — \"{rules.Passphrase(rules.correctPassphrase)}\"");
                }, ChannelAnim.None);
                return;
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.9f, 0.9f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 3f); // 실제 반지름은 SpycraftRules.overhearRadius (기본 3m)
        }
    }
}
