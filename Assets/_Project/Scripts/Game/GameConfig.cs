using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Game
{
    /// <summary>
    /// 게임 전체 설정 데이터 (⑤). 관리자가 시작할 때 Resources/Game/GameConfig 에서 읽는다.
    /// 캠페인 목록, 메인 메뉴 씬, 화면 전환 시간처럼 코드에 박지 않을 값을 둔다.
    /// 처음 파일은 메뉴 "HistoryGame/게임 데이터/MVP 캠페인 데이터 만들기"로 만든다.
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/게임/게임 설정 데이터", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        /// <summary>Resources 안의 경로 (확장자 빼고)</summary>
        public const string ResourcePath = "Game/GameConfig";

        [Tooltip("캠페인 순서 (메뉴에 보이는 순서)")]
        public List<CampaignData> campaigns = new List<CampaignData>();

        [Tooltip("메인 메뉴 씬 이름. 아직 없으면 비워 둔다")]
        public string mainMenuScene = "";

        [Header("화면 전환 (초)")]
        [Min(0f)] public float fadeOutSeconds = 0.35f;
        [Min(0f)] public float fadeInSeconds = 0.45f;

        /// <summary>모든 캠페인의 미션 (중복 없이, 캠페인·순서대로)</summary>
        public IEnumerable<MissionData> AllMissions()
        {
            var seen = new HashSet<MissionData>();
            foreach (var c in campaigns)
            {
                if (c == null)
                    continue;
                foreach (var m in c.missions)
                {
                    if (m != null && seen.Add(m))
                        yield return m;
                }
            }
        }

        public MissionData FindMission(string missionId)
        {
            foreach (var m in AllMissions())
            {
                if (m.missionId == missionId)
                    return m;
            }
            return null;
        }

        /// <summary>씬 이름으로 미션 찾기 — 맵 씬에서 바로 Play했을 때 어느 미션인지 알아낸다</summary>
        public MissionData FindMissionByScene(string sceneName)
        {
            foreach (var m in AllMissions())
            {
                if (m.sceneName == sceneName)
                    return m;
            }
            return null;
        }

        public CampaignData FindCampaignOf(MissionData mission)
        {
            foreach (var c in campaigns)
            {
                if (c != null && c.Contains(mission))
                    return c;
            }
            return null;
        }

        /// <summary>같은 캠페인 안의 다음 미션. 캠페인 마지막이면 null</summary>
        public MissionData NextMission(MissionData mission)
        {
            var c = FindCampaignOf(mission);
            return c != null ? c.NextAfter(mission) : null;
        }
    }
}
