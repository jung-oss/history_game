using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HistoryGame.Units
{
    /// <summary>
    /// 신의주 접선 암구호를 아는가 (두 요원이 함께 안다). 미션(씬)이 새로 열리면 잊는다.
    /// 아는 법: 암호문 맞춰 보기(CipherMatch.Complete) 또는 엿듣기 단서(PassphraseClue).
    /// 몰라도 말은 걸 수 있다 — 암구호 3개 가운데 짐작해 고르게 된다.
    /// </summary>
    public static class Passphrase
    {
        /// <summary>암구호를 알게 됐을 때 (어떻게, 맞는 암구호 번호). ⑤ HUD·역사 노트가 듣는다</summary>
        public static event Action<PassphraseSource, int> Learned;

        /// <summary>이 미션에서 암구호를 알고 있는가</summary>
        public static bool Known { get; private set; }

        /// <summary>처음 알게 된 방법</summary>
        public static PassphraseSource Source { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Learned = null;
            Known = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                Known = false;
        }

        /// <summary>암구호를 알게 한다. 이미 알면 아무 일도 없다</summary>
        public static void Learn(PassphraseSource source)
        {
            if (Known)
                return;
            Known = true;
            Source = source;
            Learned?.Invoke(source, SpycraftRules.Current.correctPassphrase);
        }
    }
}
