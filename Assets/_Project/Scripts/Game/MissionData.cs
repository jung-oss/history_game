using UnityEngine;

namespace HistoryGame.Game
{
    /// <summary>
    /// 미션 한 줄 (⑤ 캠페인 데이터). 새 미션은 이 에셋을 하나 만들어 캠페인에 더하면 된다 — 코드는 바꾸지 않는다.
    /// 미션 안의 진행(목표·성공·실패)은 맵 씬의 ④ 코드가 맡는다. 여기에는 "미션 밖"에서 필요한 정보만 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/게임/미션", fileName = "Mission_")]
    public class MissionData : ScriptableObject
    {
        [Tooltip("세이브에 적히는 이름. 한 번 정하면 바꾸지 않는다 (바꾸면 끝낸 기록이 사라진다)")]
        public string missionId;

        [Tooltip("메뉴·결과 화면에 보일 제목")]
        public string title;

        [Tooltip("제목 아래 한 줄 (때·곳)")]
        public string subtitle;

        [Tooltip("이 미션의 씬 파일 이름 (확장자 빼고). ④가 ⑤ 요청함에 알려 준다")]
        public string sceneName;

        [TextArea(3, 8), Tooltip("미션 선택 화면에 보일 짧은 소개. 글은 ①이 정한다")]
        public string briefing;

        [Tooltip("이 미션들을 모두 끝내야 열린다. 비어 있으면 처음부터 열림. 해금 조건은 ①이 정한다")]
        public MissionData[] requiredMissions;

        /// <summary>끝낸 미션인지 알려 주는 함수로 해금 여부를 판단한다 (세이브와 따로 둠)</summary>
        public bool IsUnlocked(System.Func<string, bool> isCompleted)
        {
            if (requiredMissions == null)
                return true;
            foreach (var m in requiredMissions)
            {
                if (m != null && (isCompleted == null || !isCompleted(m.missionId)))
                    return false;
            }
            return true;
        }

        void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(missionId))
                missionId = name;
        }
    }
}
