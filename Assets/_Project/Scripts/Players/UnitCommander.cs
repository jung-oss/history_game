using System.Collections.Generic;
using HistoryGame.Abilities;
using HistoryGame.Enemies;
using HistoryGame.Interactables;
using HistoryGame.Units;
using HistoryGame.CameraRig;
using UnityEngine;

namespace HistoryGame.Players
{
    /// <summary>
    /// 플레이어 한 명의 "지휘자" 공통 틀. 입력 장치(마우스·게임패드)마다 이 클래스를 이어받는다.
    /// - 자기 플레이어(1P/2P) 유닛만 고르고 조작한다
    /// - 능력 시작, 웅크리기, 구출, 화면 메시지
    /// - 협동 거리 제한: 다른 플레이어의 유닛과 너무 멀어지는 이동을 막는다
    /// </summary>
    public abstract class UnitCommander : MonoBehaviour
    {
        static readonly List<UnitCommander> all = new();

        /// <summary>현재 켜져 있는 모든 지휘자</summary>
        public static IReadOnlyList<UnitCommander> All => all;

        [SerializeField, Tooltip("이 지휘자가 조작하는 플레이어. 0 = 1P, 1 = 2P")]
        protected int playerIndex;

        protected readonly List<Unit> selected = new();

        string message;
        float messageTime;

        public int PlayerIndex
        {
            get => playerIndex;
            set
            {
                if (playerIndex == value)
                    return;
                ClearSelection();
                playerIndex = value;
            }
        }

        public IReadOnlyList<Unit> Selected => selected;

        /// <summary>대상을 고르는 중인 능력 (없으면 null)</summary>
        public HeroAbility Targeting { get; protected set; }

        /// <summary>화면에 잠깐 보여 줄 안내 (없으면 null)</summary>
        public string Message => Time.unscaledTime - messageTime < 2.5f ? message : null;

        /// <summary>영웅 한 명만 골랐을 때 그 영웅</summary>
        public Hero SingleHero => selected.Count == 1 ? selected[0].GetComponent<Hero>() : null;

        /// <summary>대표 유닛 (카메라·거리 제한 기준). 고른 첫 유닛</summary>
        public Unit Focus => selected.Count > 0 ? selected[0] : null;

        /// <summary>게임패드로 조작하는가 (카메라가 따라가기 모드로 바뀐다)</summary>
        public abstract bool UsesGamepad { get; }

        /// <summary>화면 능력 칸에 보일 버튼 이름</summary>
        public virtual string AbilityKeyLabel(int index) => (index + 1).ToString();

        protected virtual void OnEnable() => all.Add(this);

        protected virtual void OnDisable()
        {
            all.Remove(this);
            ClearSelection();
        }

        /// <summary>사라졌거나 내 것이 아닌 유닛을 선택에서 뺀다</summary>
        protected void CleanSelection()
        {
            for (int i = selected.Count - 1; i >= 0; i--)
            {
                var u = selected[i];
                if (u == null || !u.isActiveAndEnabled || u.OwnerIndex != playerIndex)
                {
                    if (u != null)
                        u.SetSelected(false);
                    selected.RemoveAt(i);
                }
            }

            if (Targeting != null && (SingleHero == null || Targeting.GetComponent<Hero>() != SingleHero))
                CancelTargeting();
        }

        // ───────── 능력 ─────────

        /// <summary>능력 사용 시작. 대상이 필요 없으면 바로 쓰고, 필요하면 대상 고르기로 들어간다.</summary>
        public void StartAbility(int index)
        {
            var hero = SingleHero;
            if (hero == null)
            {
                ShowMessage(selected.Count == 0 ? "영웅을 먼저 고르세요" : "능력은 영웅 한 명만 골랐을 때 쓸 수 있습니다");
                return;
            }
            if (index < 0 || index >= hero.Abilities.Count)
                return;

            var ability = hero.Abilities[index];
            if (!ability.CanUse(out string reason))
            {
                ShowMessage(reason);
                return;
            }

            if (ability.TargetType == AbilityTargetType.Self)
            {
                CancelTargeting();
                if (!hero.TryUse(ability, default, out reason))
                    ShowMessage(reason);
                return;
            }

            BeginTargeting(ability);
        }

        protected virtual void BeginTargeting(HeroAbility ability) => Targeting = ability;

        public virtual void CancelTargeting() => Targeting = null;

        /// <summary>고른 영웅에게 능력을 쓰게 한다. 성공하면 대상 고르기를 끝낸다.</summary>
        protected void UseOnTarget(AbilityTarget target)
        {
            var hero = SingleHero;
            var ability = Targeting;
            if (hero == null || ability == null)
            {
                CancelTargeting();
                return;
            }

            if (hero.TryUse(ability, target, out string reason))
                CancelTargeting();
            else
                ShowMessage(reason);
        }

        public void ToggleCrouch()
        {
            if (selected.Count == 0)
                return;

            // 하나라도 서 있으면 모두 웅크리고, 모두 웅크렸으면 모두 일어선다
            bool anyStanding = selected.Exists(u => !u.IsCrouched && !u.IsCaptured);
            foreach (var unit in selected)
                unit.SetCrouched(anyStanding);
        }

        /// <summary>고른 영웅 중 하나가 붙잡힌 동료를 구출하러 간다</summary>
        protected bool TryRescue(Unit captive)
        {
            foreach (var unit in selected)
            {
                var hero = unit.GetComponent<Hero>();
                if (hero != null && hero.TryRescue(captive))
                    return true;
            }
            ShowMessage("구출할 수 있는 영웅이 없습니다");
            return false;
        }

        /// <summary>고른 영웅 중 하나가 포박한 적을 뒤지러 간다</summary>
        protected bool TrySearch(EnemyController enemy)
        {
            foreach (var unit in selected)
            {
                var hero = unit.GetComponent<Hero>();
                if (hero != null && hero.TrySearch(enemy))
                    return true;
            }
            ShowMessage("뒤질 수 있는 영웅이 없습니다");
            return false;
        }

        /// <summary>고른 영웅 중 열쇠를 가진 영웅이 잠긴 문을 연다</summary>
        // ───────── 전달물 (기밀문서): 건네기 · 숨기기 · 꺼내기 ─────────

        const float HandoverRadius = 2.2f;

        /// <summary>
        /// 전달물 버튼 (키보드 G / 게임패드 ←). 조작 중인 영웅 기준으로 차례로:
        ///  1. 전달물을 들었고 다른 요원이 붙어 서 있으면 → 건넨다
        ///  2. 전달물을 들었고 빈 은닉처가 손에 닿으면 → 숨긴다
        ///  3. 전달물이 없고 은닉처에 전달물이 있으면 → 꺼낸다
        /// 전달물은 한 번에 한 사람만 든다.
        /// </summary>
        public void DeliveryAction()
        {
            var me = Focus;
            if (me == null || me.IsCaptured)
                return;
            if (me.GetComponent<Hero>() == null)
            {
                ShowMessage("전달물은 요원만 들 수 있습니다");
                return;
            }

            if (me.CarriesDocuments)
            {
                var partner = NearestOtherHero(me);
                if (partner != null)
                {
                    me.CarriesDocuments = false;
                    partner.CarriesDocuments = true;
                    Hero.Announce(partner, $"{me.DisplayName}이(가) {partner.DisplayName}에게 기밀문서를 건넸다");
                    return;
                }

                var stash = Stash.NearestInReach(me.transform.position);
                if (stash != null && !stash.HoldsDocuments)
                {
                    me.CarriesDocuments = false;
                    stash.Put();
                    Hero.Announce(me, $"{stash.DisplayName}에 기밀문서를 숨겼다 — 누구든 와서 꺼낼 수 있다");
                    return;
                }

                ShowMessage("건넬 동료(붙어 서기)나 빈 은닉처가 가까이 없습니다");
                return;
            }

            var full = Stash.NearestInReach(me.transform.position);
            if (full != null && full.HoldsDocuments)
            {
                full.Take();
                me.CarriesDocuments = true;
                Hero.Announce(me, $"{full.DisplayName}에서 기밀문서를 꺼냈다");
                return;
            }

            ShowMessage("들고 있는 전달물이 없습니다");
        }

        static Unit NearestOtherHero(Unit me)
        {
            Unit best = null;
            float bestDist = HandoverRadius;
            foreach (var u in Unit.All)
            {
                if (u == me || u.IsCaptured || u.GetComponent<Hero>() == null)
                    continue;
                float d = FlatDistance(u.transform.position, me.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = u;
                }
            }
            return best;
        }

        protected bool TryOpenWithKey(Door door)
        {
            foreach (var unit in selected)
            {
                var hero = unit.GetComponent<Hero>();
                if (hero != null && unit.Keys > 0 && hero.TryOpenWithKey(door))
                    return true;
            }
            ShowMessage("열쇠가 없습니다 (순사를 포박해 뒤지거나, 침투 요원의 자물쇠 따기)");
            return false;
        }

        // ───────── 선택 ─────────

        protected void Select(Unit unit)
        {
            if (selected.Contains(unit))
                return;
            selected.Add(unit);
            unit.SetSelected(true);
        }

        protected void Deselect(Unit unit)
        {
            selected.Remove(unit);
            unit.SetSelected(false);
        }

        protected void ClearSelection()
        {
            foreach (var unit in selected)
                if (unit != null)
                    unit.SetSelected(false);
            selected.Clear();
            CancelTargeting();
        }

        public void ShowMessage(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            message = text;
            messageTime = Time.unscaledTime;
        }

        // ───────── 한 화면 방식의 거리 제한 (화면 방식 옵션: CoopScreen) ─────────

        /// <summary>다른 플레이어의 대표 유닛 (없으면 null)</summary>
        protected Unit PartnerFocus()
        {
            foreach (var other in all)
            {
                if (other == this || other.playerIndex == playerIndex)
                    continue;
                var focus = other.Focus;
                if (focus != null && !focus.IsCaptured)
                    return focus;
            }
            return null;
        }

        /// <summary>from에서 to로 가도 되는가. 한 화면 방식에서 동료와 너무 멀어지는 쪽이면 false</summary>
        protected bool LeashAllows(Vector3 from, Vector3 to)
        {
            if (!CoopScreen.LeashActive)
                return true;
            var partner = PartnerFocus();
            if (partner == null)
                return true;

            float max = CoopScreen.MaxPartnerDistance;
            float dTo = FlatDistance(partner.transform.position, to);
            if (dTo <= max)
                return true;
            return dTo < FlatDistance(partner.transform.position, from); // 이미 멀다면 가까워지는 쪽만 허용
        }

        protected static string LeashMessage =>
            $"동료와 너무 멀어집니다 (한 화면 방식, 최대 {CoopScreen.MaxPartnerDistance:0}m · F2로 화면 분할)";

        protected static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
