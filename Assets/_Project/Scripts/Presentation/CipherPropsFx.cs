using System.Collections.Generic;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Presentation
{
    /// <summary>
    /// 암호 맞추기(CipherMatch) 동안 두 영웅 손에 소품을 쥐여 준다.
    ///  · 격자판을 가진 영웅(Unit.HasCipherGrid) → 오른손에 격자판
    ///  · 문서를 가진 영웅(Unit.CarriesDocuments) → 왼손에 암호문 편지
    ///  · Solved / Cancelled → 숨긴다
    /// 3D 모델(Humanoid Animator)이 없으면 캡슐 앞에 띄운다. 판정은 없다(보여 주기만).
    /// UnitFxDirector가 만든다.
    /// </summary>
    public class CipherPropsFx : MonoBehaviour
    {
        UnitFxData data;
        readonly List<GameObject> active = new();
        GameObject gridInstance;
        GameObject letterInstance;

        public void Init(UnitFxData fxData) => data = fxData;

        void OnEnable()
        {
            CipherMatch.Started += OnStarted;
            CipherMatch.Solved += OnSolved;
            CipherMatch.Cancelled += HideAll;
        }

        void OnDisable()
        {
            CipherMatch.Started -= OnStarted;
            CipherMatch.Solved -= OnSolved;
            CipherMatch.Cancelled -= HideAll;
            HideAll();
        }

        void OnSolved(bool success) => HideAll();

        void OnStarted(Hero a, Hero b)
        {
            HideAll();
            if (data == null)
                return;
            Hero gridHolder = Pick(a, b, h => h.Unit.HasCipherGrid);
            Hero letterHolder = Pick(a, b, h => h.Unit.CarriesDocuments);
            if (gridHolder != null && data.cipherGridPrefab != null)
                gridInstance = Show(ref gridInstance, data.cipherGridPrefab, gridHolder, HumanBodyBones.RightHand, 1f);
            if (letterHolder != null && data.cipherLetterPrefab != null)
                letterInstance = Show(ref letterInstance, data.cipherLetterPrefab, letterHolder, HumanBodyBones.LeftHand, -1f);
        }

        static Hero Pick(Hero a, Hero b, System.Func<Hero, bool> has)
        {
            if (a != null && a.Unit != null && has(a)) return a;
            if (b != null && b.Unit != null && has(b)) return b;
            return null;
        }

        GameObject Show(ref GameObject instance, GameObject prefab, Hero holder, HumanBodyBones bone, float side)
        {
            if (instance == null)
                instance = Instantiate(prefab);
            var t = instance.transform;
            var animator = holder.GetComponentInChildren<Animator>();
            Transform hand = animator != null && animator.isHuman ? animator.GetBoneTransform(bone) : null;
            if (hand != null)
            {
                t.SetParent(hand, false);
                t.localPosition = data.handPropOffset;
                t.localRotation = Quaternion.Euler(data.handPropEuler);
            }
            else
            {
                // 캡슐뿐일 때: 몸 앞 옆에 띄운다 (side 1 오른쪽, -1 왼쪽)
                t.SetParent(holder.transform, false);
                var o = data.capsulePropOffset;
                t.localPosition = new Vector3(o.x * side, o.y, o.z);
                t.localRotation = Quaternion.identity;
            }
            instance.SetActive(true);
            active.Add(instance);
            return instance;
        }

        void HideAll()
        {
            foreach (var go in active)
                if (go != null)
                {
                    go.SetActive(false);
                    go.transform.SetParent(transform, false);
                }
            active.Clear();
        }
    }
}
