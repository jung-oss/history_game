using HistoryGame.Interactables;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 안동 1920 맵의 역사 장치 자리 (결정 기록 12-18, ① 요청 "역사 장치 MVP 맵 자리").
    /// 판정 코드는 ②(ItemPickup·LiaisonMeeting·LiaisonCandidate·PassphraseClue), 맵 자리·목표는 ④.
    ///
    /// ① 격자판: 이륭양행 사무실 책상 위. 이륭양행 2층 사무실(교통국)은 회색 상자에서 한 층으로 줄여 둔
    ///    안쪽 사무실(안전 구역)이 맡으므로, 그 책상(Iryung_Desk)에 둔다.
    /// ② 신의주 접선: 화물 열차 앞 연락원 후보 둘(서는 간격 7m — 말 거는 거리 2.5m보다 넓게).
    ///    누가 진짜인지는 미션을 열 때 정해진다(②). 밀정에게 넘기려 하면 진짜는 숨었다가
    ///    다시 나타날 자리 2곳(화물 열차 서쪽 끝 그늘, 역 동쪽 그늘)에 차례로 나타난다.
    /// ③ 엿듣기 단서: 신의주 거리 찻집(Sinuiju_House_2) 남쪽 창가. 격자판 퍼즐을 못 풀거나 격자판을 빼앗겨도 막히지 않게.
    ///    거리 순사의 순찰로(z −30) 바로 옆이라, 순사가 지나간 틈에 멈춰 서야 한다.
    /// 후보 모델: ③의 모델 붙이기가 이름(Liaison_A·B)으로 찾게 ③ 요청함에 적음. 그 전에는 캡슐.
    /// </summary>
    public static partial class SandboxBuilder
    {
        static readonly Vector3 CipherGridPos = new Vector3(-4f, 0.95f, 49f);         // 이륭양행 사무실 책상 위
        static readonly Vector3 LiaisonAPos = new Vector3(-3.5f, 1f, -47.5f);         // 화물 열차 앞 서쪽
        static readonly Vector3 LiaisonBPos = new Vector3(3.5f, 1f, -47.5f);          // 화물 열차 앞 동쪽
        static readonly Vector3 ReappearWest = new Vector3(-16f, 1f, -49f);           // 화물 열차 1 서쪽 끝 그늘
        static readonly Vector3 ReappearEast = new Vector3(19f, 1f, -48.5f);          // 역 동쪽 그늘(Shadow_Station)
        static readonly Vector3 ClueTeaHousePos = new Vector3(-2.5f, 0f, -28.2f);     // 신의주 찻집 남쪽 창가

        static void BuildAndongSpycraft(Transform labels)
        {
            var spy = new GameObject("Spycraft").transform;

            // ① 격자판 (암호문 풀이표)
            var grid = ItemSpot(spy, "Item_CipherGrid_Iryung", CipherGridPos, "격자판");
            grid.transform.localScale = new Vector3(0.4f, 0.04f, 0.3f);
            Pickup(grid, ItemKind.CipherGrid);

            // ② 신의주 접선
            var meetingGo = new GameObject("LiaisonMeeting_Sinuiju");
            meetingGo.transform.SetParent(spy, false);
            meetingGo.transform.position = (LiaisonAPos + LiaisonBPos) * 0.5f;
            var a = LiaisonCandidateAt(meetingGo.transform, "Liaison_A", LiaisonAPos, 200f, "장사꾼 차림의 사내");
            var b = LiaisonCandidateAt(meetingGo.transform, "Liaison_B", LiaisonBPos, 160f, "지게꾼 차림의 사내");
            var p1 = Marker(meetingGo.transform, "Reappear_West", ReappearWest, 90f);
            var p2 = Marker(meetingGo.transform, "Reappear_East", ReappearEast, 270f);
            var meeting = meetingGo.AddComponent<LiaisonMeeting>();
            Edit(meeting, so =>
            {
                var c = so.FindProperty("candidates");
                c.arraySize = 2;
                c.GetArrayElementAtIndex(0).objectReferenceValue = a;
                c.GetArrayElementAtIndex(1).objectReferenceValue = b;
                var r = so.FindProperty("reappearPoints");
                r.arraySize = 2;
                r.GetArrayElementAtIndex(0).objectReferenceValue = p1;
                r.GetArrayElementAtIndex(1).objectReferenceValue = p2;
            });
            PlaceLabel(labels, "접선 자리 (연락원 후보 둘 — 하나는 밀정)", new Vector3(0f, 0f, -45.5f), 2.6f);

            // ③ 엿듣기 단서
            var clue = new GameObject("Clue_TeaHouse_Window");
            clue.transform.SetParent(spy, false);
            clue.transform.position = ClueTeaHousePos;
            var pc = clue.AddComponent<PassphraseClue>();
            Edit(pc, so => so.FindProperty("displayName").stringValue = "찻집 창가 대화");
            PlaceLabel(labels, "엿듣기: 찻집 창가 (멈춰 서기)", ClueTeaHousePos, 2.2f);
        }

        static LiaisonCandidate LiaisonCandidateAt(Transform parent, string name, Vector3 position, float yaw, string displayName)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var cand = go.AddComponent<LiaisonCandidate>();
            Edit(cand, so => so.FindProperty("displayName").stringValue = displayName);
            Label(go.transform, displayName, 1.6f, new Color(0.85f, 0.85f, 0.85f));
            return cand;
        }

        static Transform Marker(Transform parent, string name, Vector3 position, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go.transform;
        }
    }
}
