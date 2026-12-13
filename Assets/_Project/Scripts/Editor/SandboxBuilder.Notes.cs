using System.Collections.Generic;
using HistoryGame.Missions;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 미션 역사 노트의 처음 내용. 파일이 이미 있으면 덮어쓰지 않는다 (Inspector에서 고친 내용 보존).
    /// 이 코드의 내용을 바꿨으면 메뉴 "HistoryGame/역사 노트 다시 만들기 (안동 1920)"로 파일을 새로 만든다.
    /// 기록 항목은 아래 출처로 확인한 사실만 적는다. 문장은 직접 풀어 쓴 것이다.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string HistoryNoteFolder = "Assets/_Project/Data/HistoryNotes";

        const string EncyTransport = "https://encykorea.aks.ac.kr/Article/E0005594";
        const string EncyAndongBureau = "https://encykorea.aks.ac.kr/Article/E0034582";
        const string EncyHongSeongik = "https://encykorea.aks.ac.kr/Article/E0064180";
        const string EncyShawCase = "https://encykorea.aks.ac.kr/Article/E0031198";
        const string EncyYaluBridge = "https://encykorea.aks.ac.kr/Article/E0035179";

        [UnityEditor.MenuItem("HistoryGame/역사 노트 다시 만들기 (안동 1920)")]
        static void RebuildAndong1920Note()
        {
            string path = $"{HistoryNoteFolder}/Note_Andong1920.asset";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<HistoryNoteData>(path) != null)
                UnityEditor.AssetDatabase.DeleteAsset(path);
            var note = LoadAndong1920Note();
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log($"역사 노트를 새로 만들었습니다: {path}. 미션 씬의 MissionDirector가 이 파일을 가리키는지 확인하세요.");
            UnityEditor.Selection.activeObject = note;
        }

        [UnityEditor.MenuItem("HistoryGame/역사 노트 다시 만들기 (안동 1920)", true)]
        static bool CanRebuildAndong1920Note() => !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;

        static HistoryNoteData LoadAndong1920Note() =>
            LoadOrCreate<HistoryNoteData>(HistoryNoteFolder, "Note_Andong1920", n =>
            {
                n.title = "남은 문서를 옮겨라";
                n.period = "1920년 1월 · 안동(지금의 단둥)과 신의주";
                n.entries = new List<NoteEntry>
                {
                    // ── 기록 ──
                    Rec("1919년 대한민국 임시정부는 국내와 비밀리에 연락하려고 교통국을 두었다. 가장 활발했던 곳은 안동 교통사무국으로, 임시정부와 국내 사이에서 기밀문서와 위험물을 옮겼다.",
                        "한국민족문화대백과사전 「교통국」", EncyTransport),
                    Rec("안동 교통사무국은 아일랜드계 영국인 조지 루이스 쇼의 무역회사 이륭양행에 자리 잡고, 쇼의 보호 아래 움직였다. 외국인의 회사여서 일본 경찰이 쉽게 손대지 못했다.",
                        "한국민족문화대백과사전 「안동교통사무국」", EncyAndongBureau),
                    Rec("교통국은 시기마다 한글·일본 문자·아라비아 숫자·영문자를 섞은 암호를 정해 편지와 전보에 썼다.",
                        "한국민족문화대백과사전 「교통국」", EncyTransport),
                    Rec("1920년 1월, 안동 교통사무국장 홍성익이 병원에 입원해 있던 중 밀정의 밀고로 동료들과 함께 붙잡혔다. 이 일로 의주·선천·경성·평양·사리원 등지의 교통지국 조직까지 드러났다. 홍성익은 신의주감옥에서 순국했다.",
                        "한국민족문화대백과사전 「홍성익」, 「안동교통사무국」", EncyHongSeongik),
                    Rec("안동과 신의주를 잇는 압록강 철교는 1909년에 짓기 시작해 1911년에 완공된, 압록강에 놓인 첫 다리다. 조선의 철길을 만주 철길에 잇는 다리였다.",
                        "한국민족문화대백과사전 「압록강철교」", EncyYaluBridge),
                    Rec("이 다리는 가운데에 철길 한 줄, 양쪽에 폭 2.6m의 인도가 있어 사람도 걸어서 건넜다. 배가 지나갈 수 있도록 가운데 부분은 열리고 닫히는 구조였다.",
                        "한국민족문화대백과사전 「압록강철교」", EncyYaluBridge),
                    Rec("얼어붙은 압록강을 밤에 걸어서 건넌 기록도 있다. 의열단원 김상옥은 1922년 겨울 무기를 지닌 채 언 강을 건너 국내로 들어왔다.",
                        "뉴시스 (2019.9.14), 조선의열단 100주년 기획", "https://mobile.newsis.com/view/NISX20190914_0000769067"),
                    Rec("조지 루이스 쇼도 1920년 7월 신의주에서 일본 경찰에 붙잡혔다. 영국과 일본 사이의 외교 문제로 번졌고, 그해 11월 보석으로 풀려났다.",
                        "한국민족문화대백과사전 「쇼 사건」", EncyShawCase),

                    // ── 창작 ──
                    Fic("윤서진(변장 요원), 강태오(침투 요원), 뱃사공, 신의주의 연락원은 모두 가상 인물이다."),
                    Fic("윤서진: 평양 포목상 집안의 딸. 장사를 따라 안동을 오가며 일본어와 중국어를 익혔고, 1919년 만세 운동 뒤 교통국 연락원이 되었다는 설정이다."),
                    Fic("강태오: 열여섯 살에 압록강 철교 공사장에서 일한 철도 인부 출신으로, 홍성익과 함께 일한 동료라는 설정이다. 철교 공사에 연인원 51만 명이 동원된 것은 기록에 있지만, 강태오는 지어낸 인물이다."),
                    Fic("홍성익이 붙잡힌 직후 이륭양행에 남은 문서를 국내로 옮기는 이 작전은 기록에 없는 이야기다. 교통국이 실제로 하던 일(문서 전달, 국경 넘기)을 바탕으로 지어냈다."),
                    Fic("이륭양행 안을 '발견되지 않는 안전 구역'으로 둔 것은 일본 경찰이 손대기 어려웠다는 사실을 게임 규칙으로 단순하게 만든 것이다. 실제로는 1920년 7월 쇼도 붙잡혔다."),
                    Fic("건물과 거리의 배치, 헌병·순사·밀정의 위치는 게임을 위해 정한 것이다. 철교의 생김새(가운데 철길, 양쪽 인도)는 기록을 따랐지만 길이는 줄였다."),
                    Fic("철교 입구의 검문소, 검문 절차, 위조 통행증은 게임을 위해 만든 것이다. 1920년 철교에서 누가 어떻게 검문했는지는 아직 자료로 확인하지 못했다."),

                    // ── 오늘과의 연결 ──
                    Today("대한민국 헌법 전문은 '3·1운동으로 건립된 대한민국임시정부의 법통'을 잇는다고 밝힌다. 교통국은 그 임시정부와 국내를 이어 주던 숨은 길이었다.",
                        "대한민국 헌법 전문 (국가법령정보센터)", ""),
                    Today("홍성익과 조지 루이스 쇼에게는 1963년 건국훈장이 추서되었다. 나라 밖 사람의 도움도 독립운동의 한 부분으로 기억되고 있다.",
                        "한국민족문화대백과사전 「홍성익」, 「쇼 사건」", EncyHongSeongik),
                };
            });

        static NoteEntry Rec(string text, string source, string url) =>
            new() { kind = NoteKind.Record, text = text, source = source, url = url };

        static NoteEntry Fic(string text) =>
            new() { kind = NoteKind.Fiction, text = text };

        static NoteEntry Today(string text, string source, string url) =>
            new() { kind = NoteKind.Today, text = text, source = source, url = url };
    }
}
