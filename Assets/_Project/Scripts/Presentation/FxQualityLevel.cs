using System;
using UnityEngine;

namespace HistoryGame.Presentation
{
    /// <summary>
    /// 효과 품질 한 단계의 배율 (⑤ 설정 높음·보통·낮음). UnitFxData에 세 벌이 들어 있다.
    /// 판정 표시(연막 원기둥)에는 걸지 않는다 — 판정 크기는 품질과 상관없이 같아야 한다.
    /// </summary>
    [Serializable]
    public class FxQualityLevel
    {
        [Tooltip("입자 수 배율 (어떤 효과도 200개를 넘지 않는다)")]
        [Range(0.1f, 2f)] public float count = 1f;
        [Tooltip("입자 크기 배율")]
        [Range(0.2f, 2f)] public float size = 1f;
        [Tooltip("입자 수명 배율 (짧으면 연기가 덜 쌓인다)")]
        [Range(0.2f, 2f)] public float lifetime = 1f;
        [Tooltip("입자 진하기 배율")]
        [Range(0.1f, 1.5f)] public float alpha = 1f;

        public FxQualityLevel() { }

        public FxQualityLevel(float count, float size, float lifetime, float alpha)
        {
            this.count = count;
            this.size = size;
            this.lifetime = lifetime;
            this.alpha = alpha;
        }
    }
}
