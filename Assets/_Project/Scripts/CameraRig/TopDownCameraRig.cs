using HistoryGame.Players;
using HistoryGame.Units;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HistoryGame.CameraRig
{
    /// <summary>
    /// 위에서 비스듬히 내려다보는 공용 카메라. 메인 카메라 오브젝트에 직접 붙인다.
    ///
    /// - 자유 모드 (마우스 플레이어만 있을 때): WASD·방향키·화면 가장자리로 이동, 휠로 높이 조절
    /// - 따라가기 모드 (게임패드 플레이어가 있을 때):
    ///   · 두 사람이 가까우면 한 화면. 두 사람 가운데를 따라가고, 멀어질수록 높이 올라간다.
    ///   · splitDistance보다 멀어지면 화면이 동적으로 나뉜다 (분할선이 두 사람 방향에 따라 기울고 돈다).
    ///     각 카메라는 자기 플레이어를 따라가고, 다시 가까워지면 분할선이 사라지며 자연스럽게 한 화면으로 합쳐진다.
    ///
    /// 원리: 나뉠 때 1P 카메라는 "1P + 방향×(splitDistance/2)", 2P 카메라는 "2P − 방향×(splitDistance/2)"를 본다.
    /// 거리가 딱 splitDistance일 때 두 카메라가 같은 곳(가운데)을 보므로, 나뉘는 순간 화면이 튀지 않는다.
    /// 2P 카메라 화면은 렌더 텍스처에 그려, 분할선 너머 반쪽에만 합성한다 (SplitScreenMask 셰이더).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class TopDownCameraRig : MonoBehaviour
    {
        [Header("자유 모드")]
        [SerializeField] float moveSpeed = 15f;

        [SerializeField, Tooltip("마우스가 화면 가장자리에서 이 픽셀 안에 있으면 이동")]
        float edgeSize = 12f;

        [SerializeField] bool edgeScroll = true;

        [Header("높이")]
        [SerializeField, Tooltip("휠 한 칸에 바뀌는 높이(m)")]
        float zoomStep = 2f;

        [SerializeField] float minHeight = 8f;
        [SerializeField] float maxHeight = 30f;

        [SerializeField, Tooltip("카메라가 갈 수 있는 범위 (X, Z)")]
        Vector2 boundsMin = new(-50f, -50f);

        [SerializeField] Vector2 boundsMax = new(50f, 50f);

        [Header("협동: 따라가기와 화면 분할")]
        [SerializeField, Tooltip("게임패드 플레이어가 있으면 플레이어들을 따라간다")]
        bool followCoopPlayers = true;

        [SerializeField, Tooltip("두 플레이어가 1m 멀어질 때마다 올라가는 높이(m)")]
        float heightPerSpread = 0.6f;

        [SerializeField, Tooltip("따라가는 부드러움 (클수록 빠르게 붙는다)")]
        float followSharpness = 5f;

        [SerializeField, Tooltip("[화면 분할 방식] 두 플레이어가 이 거리(m)보다 멀어지면 화면이 나뉜다")]
        float splitDistance = 20f;

        [SerializeField, Tooltip("[한 화면 방식] 두 플레이어 대표 유닛이 이 거리(m)보다 멀어질 수 없다")]
        float sharedMaxDistance = 22f;

        [SerializeField, Tooltip("분할선 두께 (화면 높이 대비)")]
        float splitLineWidth = 0.004f;

        [SerializeField, Tooltip("분할선의 진하기(알파만 쓴다). 색은 1P·2P 대표 색 (PlayerColors — 인물 테두리 색과 같음)")]
        Color splitLineColor = new(0.05f, 0.05f, 0.08f, 0.9f);

        [SerializeField, Tooltip("분할 합성 셰이더 (HistoryGame/SplitScreenMask). 비우면 이름으로 찾는다")]
        Shader splitMaskShader;

        Camera cam;
        float followBaseHeight = 16f;

        // 화면 분할
        Camera secondCam;
        RenderTexture secondTexture;
        GameObject overlay;
        RawImage overlayImage;
        Material maskMaterial;
        bool wasSplit;
        bool warnedNoShader;

        static readonly int NormalId = Shader.PropertyToID("_Normal");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int LineWidthId = Shader.PropertyToID("_LineWidth");
        static readonly int LineColorId = Shader.PropertyToID("_LineColor");
        static readonly int LineColorBId = Shader.PropertyToID("_LineColorB");

        void Awake()
        {
            cam = GetComponent<Camera>();
            CoopScreen.MaxPartnerDistance = sharedMaxDistance;
        }

        void OnValidate() => CoopScreen.MaxPartnerDistance = sharedMaxDistance;

        void Start() => followBaseHeight = Mathf.Clamp(transform.position.y, minHeight, maxHeight);

        void OnDisable()
        {
            SetSplitActive(false);
            SplitScreen.SetSingle(null);
        }

        void OnDestroy()
        {
            if (secondCam != null) Destroy(secondCam.gameObject);
            if (overlay != null) Destroy(overlay);
            if (secondTexture != null) secondTexture.Release();
            if (maskMaterial != null) Destroy(maskMaterial);
        }

        void LateUpdate()
        {
            if (followCoopPlayers && TryGetFollowTargets(out Vector3 p1, out Vector3 p2, out bool hasTwo))
            {
                if (hasTwo)
                    UpdateCoop(p1, p2);
                else
                    UpdateFollowOne(p1);
            }
            else
            {
                SetSplitActive(false);
                UpdateFree();
            }
        }

        // ───────── 따라갈 대상 ─────────

        /// <summary>게임패드 플레이어가 있을 때, 1P·2P 대표 유닛 위치. 한 명만 있으면 hasTwo = false</summary>
        static bool TryGetFollowTargets(out Vector3 p1, out Vector3 p2, out bool hasTwo)
        {
            p1 = p2 = Vector3.zero;
            hasTwo = false;

            bool anyGamepad = false;
            UnitCommander c1 = null, c2 = null;
            foreach (var c in UnitCommander.All)
            {
                if (c.UsesGamepad) anyGamepad = true;
                if (c.Focus == null) continue;
                if (c.PlayerIndex == 0 && c1 == null) c1 = c;
                else if (c.PlayerIndex == 1 && c2 == null) c2 = c;
            }
            if (!anyGamepad || (c1 == null && c2 == null))
                return false;

            if (c1 != null && c2 != null)
            {
                p1 = c1.Focus.transform.position;
                p2 = c2.Focus.transform.position;
                hasTwo = true;
            }
            else
            {
                p1 = (c1 != null ? c1 : c2).Focus.transform.position;
            }
            return true;
        }

        // ───────── 따라가기 ─────────

        void UpdateFollowOne(Vector3 p)
        {
            SetSplitActive(false);
            ReadZoom();
            float height = Mathf.Clamp(followBaseHeight, minHeight, maxHeight);
            MoveToward(transform, p, height);
            SplitScreen.SetSingle(cam);
        }

        void UpdateCoop(Vector3 p1, Vector3 p2)
        {
            ReadZoom();

            Vector3 d = p2 - p1;
            d.y = 0f;
            float dist = d.magnitude;
            Vector3 dir = dist > 0.01f ? d / dist : Vector3.forward;

            bool shared = CoopScreen.Mode == CoopScreenMode.SharedScreen;

            // 멀어질수록 올라간다. 화면 분할 방식은 나뉜 뒤 그 높이를 유지한다
            float spread = Mathf.Min(dist, shared ? sharedMaxDistance : splitDistance);
            float height = Mathf.Clamp(followBaseHeight + spread * heightPerSpread, minHeight, maxHeight);

            bool split = !shared && dist > splitDistance;
            Vector3 mid = (p1 + p2) * 0.5f;
            float half = splitDistance * 0.5f;
            Vector3 targetA = split ? p1 + dir * half : mid;
            Vector3 targetB = split ? p2 - dir * half : mid;

            MoveToward(transform, targetA, height);

            if (!split)
            {
                SetSplitActive(false);
                SplitScreen.SetSingle(cam);
                return;
            }

            if (!EnsureSplitObjects())
            {
                SplitScreen.SetSingle(cam);
                return; // 셰이더를 못 찾으면 한 화면으로
            }

            if (!wasSplit)
                secondCam.transform.position = transform.position; // 나뉘는 순간 같은 화면에서 출발
            SetSplitActive(true);
            secondCam.transform.rotation = transform.rotation;
            MoveToward(secondCam.transform, targetB, height);

            // 분할선 방향: 1P → 2P 방향을 화면에 투영한 것이 법선
            float aspect = Screen.width / Mathf.Max(1f, Screen.height);
            Vector3 v0 = cam.WorldToViewportPoint(targetA);
            Vector3 v1 = cam.WorldToViewportPoint(targetA + dir);
            var normal = new Vector2((v1.x - v0.x) * aspect, v1.y - v0.y);
            if (normal.sqrMagnitude < 0.000001f)
                normal = Vector2.right;
            normal.Normalize();

            // 분할선: 1P 쪽 반은 1P 색, 2P 쪽 반은 2P 색. 나뉜 직후에는 옅게, 멀어질수록 진하게
            float lineAlpha = splitLineColor.a * Mathf.Clamp01((dist - splitDistance) / 3f);
            var lineColor = PlayerColors.Get(0);
            var lineColorB = PlayerColors.Get(1);
            lineColor.a = lineAlpha;
            lineColorB.a = lineAlpha;

            maskMaterial.SetVector(NormalId, new Vector4(normal.x, normal.y, 0f, 0f));
            maskMaterial.SetFloat(AspectId, aspect);
            maskMaterial.SetFloat(LineWidthId, splitLineWidth);
            maskMaterial.SetColor(LineColorId, lineColor);
            maskMaterial.SetColor(LineColorBId, lineColorB);

            SplitScreen.SetSplit(cam, secondCam, normal);
        }

        void ReadZoom()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return;
            float scroll = mouse.scroll.ReadValue().y;
            if (!Mathf.Approximately(scroll, 0f))
                followBaseHeight = Mathf.Clamp(followBaseHeight - Mathf.Sign(scroll) * zoomStep, minHeight, maxHeight);
        }

        /// <summary>카메라가 내려다보는 각도를 유지한 채, 시선이 target(유닛 중심)의 발밑에 닿도록 옮긴다</summary>
        void MoveToward(Transform t, Vector3 target, float height)
        {
            float pitch = Mathf.Max(10f, t.eulerAngles.x) * Mathf.Deg2Rad;
            float along = height / Mathf.Sin(pitch);
            float groundY = target.y - 1f; // 유닛 중심 → 발밑
            Vector3 desired = new Vector3(target.x, groundY, target.z) - t.forward * along;

            desired.x = Mathf.Clamp(desired.x, boundsMin.x, boundsMax.x);
            desired.z = Mathf.Clamp(desired.z, boundsMin.y, boundsMax.y);

            float k = 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime);
            t.position = Vector3.Lerp(t.position, desired, k);
        }

        // ───────── 화면 분할 준비 ─────────

        bool EnsureSplitObjects()
        {
            if (maskMaterial == null)
            {
                var shader = splitMaskShader != null ? splitMaskShader : Shader.Find("HistoryGame/SplitScreenMask");
                if (shader == null)
                {
                    if (!warnedNoShader)
                        Debug.LogWarning("SplitScreenMask 셰이더를 찾지 못해 화면을 나누지 않습니다.");
                    warnedNoShader = true;
                    return false;
                }
                maskMaterial = new Material(shader) { name = "SplitScreenMask" };
            }

            if (secondCam == null)
            {
                var go = new GameObject("SplitCamera_2P");
                secondCam = go.AddComponent<Camera>();
                secondCam.CopyFrom(cam);
                secondCam.depth = cam.depth - 1f;
                secondCam.enabled = false;
            }

            // 화면 크기와 같은 렌더 텍스처 (창 크기가 바뀌면 다시 만든다)
            if (secondTexture == null || secondTexture.width != Screen.width || secondTexture.height != Screen.height)
            {
                if (secondTexture != null)
                    secondTexture.Release();
                secondTexture = new RenderTexture(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height), 24)
                {
                    name = "SplitCamera_2P_Texture"
                };
                secondCam.targetTexture = secondTexture;
                if (overlayImage != null)
                    overlayImage.texture = secondTexture;
            }

            if (overlay == null)
            {
                overlay = new GameObject("SplitScreenOverlay");
                var canvas = overlay.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = -100; // 다른 UI보다 아래, 3D 화면보다 위

                var imageGo = new GameObject("SecondView");
                imageGo.transform.SetParent(overlay.transform, false);
                overlayImage = imageGo.AddComponent<RawImage>();
                overlayImage.raycastTarget = false;
                overlayImage.material = maskMaterial;
                overlayImage.texture = secondTexture;

                var rect = overlayImage.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                overlay.SetActive(false);
            }
            return true;
        }

        void SetSplitActive(bool active)
        {
            if (secondCam != null)
                secondCam.enabled = active;
            if (overlay != null)
                overlay.SetActive(active);
            wasSplit = active;
        }

        // ───────── 자유 이동 ─────────

        void UpdateFree()
        {
            SplitScreen.SetSingle(cam);

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var input = Vector2.zero;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
            }

            if (edgeScroll && mouse != null && Application.isFocused)
            {
                Vector2 p = mouse.position.ReadValue();
                bool inside = p.x >= 0f && p.y >= 0f && p.x <= Screen.width && p.y <= Screen.height;
                if (inside)
                {
                    if (p.x < edgeSize) input.x -= 1f;
                    if (p.x > Screen.width - edgeSize) input.x += 1f;
                    if (p.y < edgeSize) input.y -= 1f;
                    if (p.y > Screen.height - edgeSize) input.y += 1f;
                }
            }

            // 카메라가 바라보는 방향 기준으로 땅과 평행하게 이동
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = transform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 move = forward * input.y + right * input.x;
            if (move.sqrMagnitude > 1f)
                move.Normalize();

            Vector3 pos = transform.position + move * (moveSpeed * Time.unscaledDeltaTime);

            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (!Mathf.Approximately(scroll, 0f))
                    pos.y -= Mathf.Sign(scroll) * zoomStep;
            }

            pos.y = Mathf.Clamp(pos.y, minHeight, maxHeight);
            pos.x = Mathf.Clamp(pos.x, boundsMin.x, boundsMax.x);
            pos.z = Mathf.Clamp(pos.z, boundsMin.y, boundsMax.y);
            transform.position = pos;
            followBaseHeight = pos.y;
        }
    }
}
