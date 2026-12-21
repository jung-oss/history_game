using HistoryGame.Abilities;
using HistoryGame.Enemies;
using HistoryGame.Interactables;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 확인용: ②가 내보내는 신호를 Console에 찍는다. 화면 UI가 아니다.
    /// 쓰는 법: Play 중에 아무 오브젝트에 Add Component → Signal Logger. (Play 중에 붙이면 씬에 저장되지 않는다)
    /// </summary>
    public class SignalLogger : MonoBehaviour
    {
        [SerializeField, Tooltip("시전 시작·끝 (끝까지 했는지 / 취소)")] bool channel = true;
        [SerializeField, Tooltip("재사용 대기·도구 개수")] bool abilities = true;
        [SerializeField, Tooltip("소지품·선택·붙잡힘")] bool units = true;
        [SerializeField, Tooltip("기력 (정수가 바뀔 때마다라 많이 찍힌다)")] bool energy;
        [SerializeField, Tooltip("경계 단계·짖기·연막·돌")] bool enemies = true;
        [SerializeField, Tooltip("감시 카드·몸수색·암호·접선·줍기")] bool spycraft = true;
        [SerializeField, Tooltip("발소리 판정 (걸을 때마다라 많이 찍힌다)")] bool footsteps;
        [SerializeField, Tooltip("이동 지점 지나기·못 지남·밧줄, 등불 돌려 비추기")] bool traversal = true;

        void OnEnable()
        {
            Hero.ChannelStarted += OnChannelStarted;
            Hero.ChannelEnded += OnChannelEnded;
            Hero.EnergyChanged += OnEnergy;
            HeroAbility.CooldownStarted += OnCooldownStarted;
            HeroAbility.CooldownEnded += OnCooldownEnded;
            HeroAbility.ChargesChanged += OnCharges;
            Unit.InventoryChanged += OnInventory;
            Unit.SelectionChanged += OnSelection;
            Unit.Captured += OnCaptured;
            Unit.Released += OnReleased;
            EnemyController.AlertChanged += OnAlert;
            EnemyController.Barked += OnBarked;
            SmokeCloud.Spawned += OnSmoke;
            StoneProjectile.Landed += OnStone;
            SurveillanceCard.SlotFilled += OnSlot;
            BodySearch.Found += OnBodySearch;
            CipherMatch.AvailabilityChanged += OnCipherAvail;
            CipherMatch.Started += OnCipherStarted;
            Passphrase.Learned += OnPassphrase;
            LiaisonCandidate.ReachChanged += OnLiaisonReach;
            LiaisonCandidate.Spoke += OnLiaisonSpoke;
            LiaisonMeeting.SpyHandoverAttempted += OnSpyHandover;
            LiaisonMeeting.GenuineReappeared += OnReappeared;
            ItemPickup.PickedUp += OnItem;
            FootstepNoise.Stepped += OnStep;
            TraversalMover.Started += OnTraverseStarted;
            TraversalMover.Finished += OnTraverseFinished;
            TraversalMover.Refused += OnTraverseRefused;
            TraversalMover.Boosted += OnBoost;
            TraversalPoint.RopeChanged += OnRope;
            EnemyController.SweepStarted += OnSweep;
            EnemyController.FriskStarted += OnFriskStarted;
            EnemyController.FriskEnded += OnFriskEnded;
            LiaisonMeeting.CandidateSteppedAway += OnSteppedAway;
        }

        void OnDisable()
        {
            Hero.ChannelStarted -= OnChannelStarted;
            Hero.ChannelEnded -= OnChannelEnded;
            Hero.EnergyChanged -= OnEnergy;
            HeroAbility.CooldownStarted -= OnCooldownStarted;
            HeroAbility.CooldownEnded -= OnCooldownEnded;
            HeroAbility.ChargesChanged -= OnCharges;
            Unit.InventoryChanged -= OnInventory;
            Unit.SelectionChanged -= OnSelection;
            Unit.Captured -= OnCaptured;
            Unit.Released -= OnReleased;
            EnemyController.AlertChanged -= OnAlert;
            EnemyController.Barked -= OnBarked;
            SmokeCloud.Spawned -= OnSmoke;
            StoneProjectile.Landed -= OnStone;
            SurveillanceCard.SlotFilled -= OnSlot;
            BodySearch.Found -= OnBodySearch;
            CipherMatch.AvailabilityChanged -= OnCipherAvail;
            CipherMatch.Started -= OnCipherStarted;
            Passphrase.Learned -= OnPassphrase;
            LiaisonCandidate.ReachChanged -= OnLiaisonReach;
            LiaisonCandidate.Spoke -= OnLiaisonSpoke;
            LiaisonMeeting.SpyHandoverAttempted -= OnSpyHandover;
            LiaisonMeeting.GenuineReappeared -= OnReappeared;
            ItemPickup.PickedUp -= OnItem;
            FootstepNoise.Stepped -= OnStep;
            TraversalMover.Started -= OnTraverseStarted;
            TraversalMover.Finished -= OnTraverseFinished;
            TraversalMover.Refused -= OnTraverseRefused;
            TraversalMover.Boosted -= OnBoost;
            TraversalPoint.RopeChanged -= OnRope;
            EnemyController.SweepStarted -= OnSweep;
            EnemyController.FriskStarted -= OnFriskStarted;
            EnemyController.FriskEnded -= OnFriskEnded;
            LiaisonMeeting.CandidateSteppedAway -= OnSteppedAway;
        }

        static void Log(string text) => Debug.Log($"[신호] {text}");

        void OnChannelStarted(Hero h, string label, float seconds) { if (channel) Log($"{h.DisplayName} 시전 시작: {label} {seconds:0.0}초"); }
        void OnChannelEnded(Hero h, bool done) { if (channel) Log($"{h.DisplayName} 시전 끝: {(done ? "끝까지 함" : "취소")}"); }
        void OnEnergy(Hero h, float now, float max) { if (energy) Log($"{h.DisplayName} 기력 {now:0}/{max:0}"); }
        void OnCooldownStarted(HeroAbility a, float s) { if (abilities) Log($"{a.DisplayName} 재사용 대기 {s:0.0}초"); }
        void OnCooldownEnded(HeroAbility a) { if (abilities) Log($"{a.DisplayName} 다시 쓸 수 있음"); }
        void OnCharges(HeroAbility a, int n) { if (abilities) Log($"{a.DisplayName} 남은 {a.ToolName} {n}"); }
        void OnInventory(Unit u) { if (units) Log($"{u.DisplayName} 소지품: 통행증 {u.Passes.Count}, 열쇠 {u.Keys}, 수첩 {u.HasSpyNotebook}, 문서 {u.CarriesDocuments}"); }
        void OnSelection(Unit u, bool on) { if (units) Log($"{u.OwnerIndex + 1}P {u.DisplayName} {(on ? "선택" : "선택 풂")}"); }
        void OnCaptured(Unit u) { if (units) Log($"{u.DisplayName} 붙잡힘"); }
        void OnReleased(Unit u) { if (units) Log($"{u.DisplayName} 구출됨"); }

        void OnAlert(AlertChange c)
        {
            if (!enemies) return;
            string who = c.SpottedUnit != null ? $"{c.SpottedOwner + 1}P {c.SpottedUnit.DisplayName}" : "요원 없음";
            Log($"{c.Enemy.name}: {c.Previous} → {c.State} (적 위치 {c.EnemyPosition:F1}, {who})");
        }

        void OnBarked(EnemyController dog, Vector3 at, float radius) { if (enemies) Log($"{dog.name} 짖음 (반경 {radius:0}m)"); }
        void OnSmoke(SmokeCloud s) { if (enemies) Log($"연막 {s.Center:F1} 반경 {s.Radius:0.0}m {s.Duration:0}초"); }
        void OnStone(Vector3 at, float radius) { if (enemies) Log($"돌 떨어짐 {at:F1} 소리 반경 {radius:0.0}m"); }

        void OnSlot(Hero h, SurveillanceSlot slot, string detail) { if (spycraft) Log($"{h.DisplayName} 감시 카드 칸: {slot} {detail}"); }
        void OnBodySearch(Unit u, bool grid, bool notebook) { if (spycraft) Log($"{u.DisplayName} 몸수색: 격자판 빼앗김 {grid}, 밀정 수첩 {notebook}"); }
        void OnCipherAvail(Hero a, Hero b, bool on) { if (spycraft) Log($"맞춰 보기 {(on ? "가능" : "불가")}: {a.DisplayName} + {(b != null ? b.DisplayName : "-")}"); }
        void OnCipherStarted(Hero a, Hero b) { if (spycraft) Log($"맞춰 보기 시작: {a.DisplayName} + {b.DisplayName}"); }
        void OnPassphrase(PassphraseSource src, int index) { if (spycraft) Log($"암구호를 앎 ({src}, {index}번)"); }
        void OnLiaisonReach(Hero h, LiaisonCandidate c, bool on) { if (spycraft) Log($"{c.DisplayName}에게 {(on ? "말 걸 수 있음" : "멀어짐")}: {h.DisplayName}"); }
        void OnLiaisonSpoke(Hero h, LiaisonCandidate c, int index, LiaisonReply reply) { if (spycraft) Log($"{c.DisplayName}: {index}번 암구호 → {reply}"); }
        void OnSpyHandover(Hero h, LiaisonCandidate spy) { if (spycraft) Log($"{h.DisplayName}가 밀정 {spy.DisplayName}에게 넘기려 함 → 경보"); }
        void OnReappeared(LiaisonCandidate c, Vector3 at) { if (spycraft) Log($"진짜 연락원 {c.DisplayName} 다시 나타남 {at:F1}"); }
        void OnStep(Unit u, Vector3 at, float radius) { if (footsteps) Log($"{u.DisplayName} 발소리 반경 {radius:0.0}m"); }
        void OnFriskStarted(EnemyController e, Unit u, float s) { if (spycraft) Log($"{e.name}가 {u.DisplayName} 몸수색 시작 ({s:0}초)"); }
        void OnFriskEnded(EnemyController e, Unit u, FriskResult r) { if (spycraft) Log($"{e.name} 몸수색 끝: {r}"); }
        void OnSteppedAway(LiaisonCandidate c, float s) { if (spycraft) Log($"{c.DisplayName} 자리를 뜸 ({s:0}초)"); }
        void OnItem(Unit u, ItemKind kind) { if (spycraft) Log($"{u.DisplayName} 주움: {kind}"); }
        void OnTraverseStarted(Unit u, TraversalKind k, float s) { if (traversal) Log($"{u.DisplayName} 이동 지점 {(int)k} {k} 지나기 ({s:0.0}초)"); }
        void OnTraverseFinished(Unit u, TraversalKind k) { if (traversal) Log($"{u.DisplayName} 이동 지점 {(int)k} {k} 다 지남"); }
        void OnTraverseRefused(Unit u, TraversalKind k) { if (traversal) Log($"{u.DisplayName}은(는) 이동 지점 {(int)k} {k}을(를) 못 지난다 — 멈춤"); }
        void OnBoost(Unit u, Unit helper, float s) { if (traversal) Log($"{helper.DisplayName}이(가) {u.DisplayName}을(를) 받쳐 올림 ({s:0.0}초)"); }
        void OnRope(TraversalPoint p, bool hung) { if (traversal) Log($"{p.name} 밧줄 {(hung ? "걸림" : "끊김")}"); }
        void OnSweep(EnemyController e, float deg, float s) { if (traversal) Log($"{e.name} 등불 돌려 비추기 {deg:0}도 ({s:0.0}초)"); }
    }
}
