using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 미션을 처음 열 때 정해 두고, 같은 게임을 켜 둔 동안 다시 불러와도 바뀌지 않는 판정 값.
    /// (연락원 중 누가 진짜인가 등. "다시 불러오기로 결과를 바꿀 수 없게" — 검문소 판정 값과 같은 규칙)
    /// 게임을 껐다 켜도 같게 하려면 ⑤가 저장할 때 Export로 꺼내고, 불러올 때 Set으로 되돌린다.
    /// </summary>
    public static class SessionSeed
    {
        static readonly Dictionary<string, int> seeds = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => seeds.Clear();

        /// <summary>key의 판정 값. 처음 묻는 key면 새로 정한다</summary>
        public static int Get(string key)
        {
            if (!seeds.TryGetValue(key, out int value))
            {
                value = Random.Range(0, int.MaxValue);
                seeds[key] = value;
            }
            return value;
        }

        /// <summary>저장에서 되살린다 (⑤)</summary>
        public static void Set(string key, int value) => seeds[key] = value;

        /// <summary>저장할 값 모두 (⑤)</summary>
        public static IReadOnlyDictionary<string, int> Export() => seeds;

        /// <summary>새 미션을 시작할 때(이어 하기가 아닐 때) 그 미션의 값을 지운다 (⑤)</summary>
        public static void ClearPrefix(string prefix)
        {
            var remove = new List<string>();
            foreach (var k in seeds.Keys)
                if (k.StartsWith(prefix))
                    remove.Add(k);
            foreach (var k in remove)
                seeds.Remove(k);
        }
    }
}
