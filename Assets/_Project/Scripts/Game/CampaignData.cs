using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Game
{
    /// <summary>
    /// 캠페인 하나 = 순서대로 놓인 미션 목록 (⑤ 캠페인 데이터).
    /// 캠페인 구성·미션 순서는 ①이 정하고, ⑤가 이 에셋에 옮긴다.
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/게임/캠페인", fileName = "Campaign_")]
    public class CampaignData : ScriptableObject
    {
        [Tooltip("세이브에 적히는 이름. 한 번 정하면 바꾸지 않는다")]
        public string campaignId;

        public string title;

        [Tooltip("제목 아래 한 줄 (시대·주인공)")]
        public string subtitle;

        [Tooltip("미션 순서")]
        public List<MissionData> missions = new List<MissionData>();

        public bool Contains(MissionData mission) => mission != null && missions.Contains(mission);

        /// <summary>이 캠페인에서 mission 다음 미션. 마지막이면 null</summary>
        public MissionData NextAfter(MissionData mission)
        {
            int i = missions.IndexOf(mission);
            if (i < 0)
                return null;
            for (int j = i + 1; j < missions.Count; j++)
            {
                if (missions[j] != null)
                    return missions[j];
            }
            return null;
        }

        void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(campaignId))
                campaignId = name;
        }
    }
}
