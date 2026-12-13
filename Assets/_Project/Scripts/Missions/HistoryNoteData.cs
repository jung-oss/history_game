using System;
using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Missions
{
    public enum NoteKind
    {
        Record,  // 기록: 사료·백과사전으로 확인된 사실
        Fiction, // 창작: 게임을 위해 지어낸 것
        Today    // 오늘과의 연결
    }

    [Serializable]
    public class NoteEntry
    {
        public NoteKind kind;

        [TextArea(2, 6)] public string text;

        [Tooltip("출처 이름 (기록·오늘과의 연결에는 반드시 적는다)")]
        public string source;

        [Tooltip("출처 주소 (있으면)")]
        public string url;
    }

    /// <summary>
    /// 미션 하나의 역사 노트. 미션이 끝나면 "기록 / 창작 / 오늘과의 연결" 순서로 보여 준다.
    /// 사실 확인 기준: 한국민족문화대백과사전, 교과서 수준의 통설.
    /// 만들기: Project 창 오른쪽 클릭 → Create → HistoryGame → History Note
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/History Note", fileName = "Note_")]
    public class HistoryNoteData : ScriptableObject
    {
        public string title = "역사 노트";
        public string period = "";
        public List<NoteEntry> entries = new();

        /// <summary>한 종류의 항목만 골라낸다</summary>
        public List<NoteEntry> Of(NoteKind kind)
        {
            var result = new List<NoteEntry>();
            foreach (var e in entries)
                if (e != null && e.kind == kind)
                    result.Add(e);
            return result;
        }
    }
}
