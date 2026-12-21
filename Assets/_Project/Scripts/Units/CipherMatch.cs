using System;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 나눠 든 암호의 "맞춰 보기" (결정 기록 2026-12-18 B).
    /// 기밀문서(암호문)를 든 요원과 격자판을 든 요원이 붙어 서면(같은 사람이 둘 다 들었어도, 다른 요원이 곁에 있어야 함)
    /// 맞춰 보기를 할 수 있다. 화면(퍼즐)은 ⑤가 그린다.
    ///
    /// 흐름: Hero가 매 프레임 확인 → AvailabilityChanged(된다/안 된다)
    ///   → 플레이어가 고르면 Begin(a) → Started(a, b) → ⑤ 퍼즐 화면
    ///   → 풀거나 건너뛰면 ⑤가 Complete(건너뛰었나) → Solved + 암구호를 앎(Passphrase)
    /// 퍼즐 중에도 게임 시간과 적은 계속 움직인다. 두 요원이 떨어지거나 붙잡히면 Cancel.
    /// </summary>
    public static class CipherMatch
    {
        /// <summary>맞춰 보기를 할 수 있게 되거나 못 하게 됐을 때 (요원, 곁의 동료, 할 수 있나)</summary>
        public static event Action<Hero, Hero, bool> AvailabilityChanged;

        /// <summary>맞춰 보기를 시작했을 때 (요원, 동료) → ⑤ 퍼즐 화면을 연다</summary>
        public static event Action<Hero, Hero> Started;

        /// <summary>퍼즐을 풀었을 때 (건너뛰었나). 암구호를 알게 된다</summary>
        public static event Action<bool> Solved;

        /// <summary>맞춰 보기가 중간에 끊겼을 때 (떨어짐·붙잡힘·물건을 잃음) → ⑤ 퍼즐 화면을 닫는다</summary>
        public static event Action Cancelled;

        static Hero activeA;
        static Hero activeB;

        /// <summary>지금 맞춰 보는 중인가</summary>
        public static bool InProgress => activeA != null;

        /// <summary>이미 풀었는가 (= 암구호를 앎). 풀었으면 더 할 일이 없다</summary>
        public static bool Done => Passphrase.Known && Passphrase.Source == PassphraseSource.CipherPuzzle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            AvailabilityChanged = null;
            Started = null;
            Solved = null;
            Cancelled = null;
            activeA = null;
            activeB = null;
        }

        /// <summary>a 곁에서 함께 맞춰 볼 동료 (없으면 null). 둘이 합쳐 암호문과 격자판을 다 지녀야 한다</summary>
        public static Hero FindPartner(Hero a)
        {
            if (a == null || Passphrase.Known || !Ready(a.Unit))
                return null;

            float maxDist = SpycraftRules.Current.cipherMatchDistance;
            foreach (var u in Unit.All)
            {
                if (u == a.Unit || !Ready(u))
                    continue;
                var b = u.GetComponent<Hero>();
                if (b == null)
                    continue;
                bool hasLetter = a.Unit.CarriesDocuments || u.CarriesDocuments;
                bool hasGrid = a.Unit.HasCipherGrid || u.HasCipherGrid;
                if (!hasLetter || !hasGrid)
                    continue;
                Vector3 d = u.transform.position - a.transform.position;
                d.y = 0f;
                if (d.magnitude <= maxDist)
                    return b;
            }
            return null;
        }

        static bool Ready(Unit u) => u != null && u.isActiveAndEnabled && !u.IsCaptured;

        /// <summary>맞춰 보기를 시작한다 (입력·⑤ 화면의 단추가 부른다). 시작했으면 true</summary>
        public static bool Begin(Hero a)
        {
            if (InProgress)
                return false;
            var b = FindPartner(a);
            if (b == null)
                return false;
            activeA = a;
            activeB = b;
            a.CancelActions();
            b.CancelActions();
            Started?.Invoke(a, b);
            return true;
        }

        /// <summary>⑤ 퍼즐 화면이 부른다: 풀었다(skipped = 건너뛰기 단추로 동료가 대신 풂)</summary>
        public static void Complete(bool skipped)
        {
            if (!InProgress)
                return;
            activeA = null;
            activeB = null;
            Passphrase.Learn(PassphraseSource.CipherPuzzle);
            Solved?.Invoke(skipped);
        }

        /// <summary>맞춰 보는 중에 조건이 깨졌는지 확인한다 (Hero가 매 프레임 부른다)</summary>
        internal static void CheckActive()
        {
            if (!InProgress)
                return;
            if (activeA != null && activeB != null && FindPartnerPair(activeA, activeB))
                return;
            activeA = null;
            activeB = null;
            Cancelled?.Invoke();
        }

        static bool FindPartnerPair(Hero a, Hero b)
        {
            if (!Ready(a.Unit) || !Ready(b.Unit))
                return false;
            bool hasLetter = a.Unit.CarriesDocuments || b.Unit.CarriesDocuments;
            bool hasGrid = a.Unit.HasCipherGrid || b.Unit.HasCipherGrid;
            Vector3 d = b.transform.position - a.transform.position;
            d.y = 0f;
            return hasLetter && hasGrid && d.magnitude <= SpycraftRules.Current.cipherMatchDistance;
        }

        /// <summary>Hero가 자기 상태가 바뀌었을 때 알린다</summary>
        internal static void NotifyAvailability(Hero a, Hero partner, bool available) =>
            AvailabilityChanged?.Invoke(a, partner, available);
    }
}
