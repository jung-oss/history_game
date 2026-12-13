using UnityEngine;

namespace HistoryGame.CameraRig
{
    /// <summary>
    /// 지금 화면이 나뉘어 있는지, 화면의 어느 쪽이 어느 카메라인지 알려 주는 도우미.
    /// TopDownCameraRig가 매 프레임 상태를 정하고, 클릭·머리 위 표시를 그리는 코드가 이것을 쓴다.
    ///
    /// 화면 좌표는 Input System과 같이 "아래가 0"인 픽셀 좌표다.
    /// </summary>
    public static class SplitScreen
    {
        static Camera camA;   // 1P 쪽 (메인 카메라, 화면에 바로 그림)
        static Camera camB;   // 2P 쪽 (렌더 텍스처에 그려 분할선 너머에 합성)
        static Vector2 normal = Vector2.right;
        static bool split;

        /// <summary>지금 화면이 나뉘어 있는가</summary>
        public static bool IsSplit => split && camA != null && camB != null;

        /// <summary>분할선의 법선 (화면 비율을 맞춘 좌표, 1P 쪽 → 2P 쪽)</summary>
        public static Vector2 Normal => normal;

        static Camera Main => camA != null ? camA : Camera.main;

        internal static void SetSplit(Camera a, Camera b, Vector2 splitNormal)
        {
            camA = a;
            camB = b;
            normal = splitNormal.sqrMagnitude > 0.0001f ? splitNormal.normalized : Vector2.right;
            split = true;
        }

        internal static void SetSingle(Camera a)
        {
            camA = a;
            camB = null;
            split = false;
        }

        /// <summary>이 화면 위치를 맡은 카메라 (클릭 → 레이 계산에 쓴다)</summary>
        public static Camera CameraAt(Vector2 screenPos)
        {
            if (!IsSplit)
                return Main;
            return IsOnSideB(screenPos) ? camB : camA;
        }

        /// <summary>
        /// 월드 위치가 화면 어디에 보이는지. 나뉜 화면이면 그 위치가 실제로 보이는 쪽의 카메라로 계산한다.
        /// 보이지 않으면 false.
        /// </summary>
        public static bool WorldToScreen(Vector3 world, out Vector3 screenPoint)
        {
            var a = Main;
            if (a == null)
            {
                screenPoint = default;
                return false;
            }

            screenPoint = a.WorldToScreenPoint(world);
            if (!IsSplit)
                return screenPoint.z > 0f;

            if (screenPoint.z > 0f && !IsOnSideB(screenPoint))
                return true;

            screenPoint = camB.WorldToScreenPoint(world);
            return screenPoint.z > 0f && IsOnSideB(screenPoint);
        }

        static bool IsOnSideB(Vector2 screenPos)
        {
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            var p = new Vector2(screenPos.x / w - 0.5f, screenPos.y / h - 0.5f);
            p.x *= w / h;
            return Vector2.Dot(p, normal) >= 0f;
        }
    }
}
