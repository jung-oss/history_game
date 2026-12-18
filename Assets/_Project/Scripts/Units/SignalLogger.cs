using HistoryGame.Abilities;
using HistoryGame.Enemies;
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
    }
}
