using HistoryGame.CameraRig;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HistoryGame.Players
{
    /// <summary>
    /// 거실 협동 참여 관리: 누가 어떤 입력 장치로 1P·2P를 맡는지 정한다.
    ///
    /// - 처음: 1P = 키보드·마우스, 2P = 비어 있음
    /// - 게임패드에서 A 또는 Start → 빈 2P 자리에 참여
    /// - 2P가 이미 있을 때 다른 게임패드에서 A 또는 Start → 그 패드가 1P를 넘겨받는다 (마우스는 쉰다)
    /// - 1P 패드가 빠지면 1P는 다시 키보드·마우스로 돌아간다
    /// - F2 또는 참여한 패드의 Select(View): 화면 방식 바꾸기 (한 화면 ↔ 화면 분할, CoopScreen)
    /// - 2P 패드가 없을 때 Tab: 키보드·마우스로 1P ↔ 2P 유닛 조작 전환 (혼자 시험용)
    /// </summary>
    public class CoopSession : MonoBehaviour
    {
        public enum Player1Input
        {
            KeyboardMouse, // 1P = 키보드·마우스로 시작 (두 번째 패드가 들어오면 넘겨받음)
            Gamepad        // 1P도 처음부터 게임패드 (첫 패드 = 1P, 두 번째 패드 = 2P)
        }

        [SerializeField] Player1Input player1Input = Player1Input.KeyboardMouse;

        [SerializeField] MouseUnitCommander mouseCommander;
        [SerializeField] GamepadUnitCommander gamepad1P;
        [SerializeField] GamepadUnitCommander gamepad2P;

        /// <summary>화면에 보여 줄 참여 안내 (HeroHud가 그린다)</summary>
        public static string JoinHint { get; private set; }

        void Start()
        {
            if (mouseCommander != null)
            {
                mouseCommander.enabled = player1Input == Player1Input.KeyboardMouse;
                mouseCommander.PlayerIndex = 0;
            }
            if (gamepad1P != null)
                gamepad1P.Unassign();
            if (gamepad2P != null)
                gamepad2P.Unassign();
        }

        void OnDisable() => JoinHint = null;

        void Update()
        {
            HandleJoins();
            HandlePad1PLeft();
            HandleSoloSwitch();
            HandleScreenModeToggle();
            JoinHint = BuildHint();
        }

        void HandleScreenModeToggle()
        {
            var kb = Keyboard.current;
            bool pressed = kb != null && kb.f2Key.wasPressedThisFrame;
            foreach (var c in UnitCommander.All)
                if (c is GamepadUnitCommander g && g.Device != null && g.Device.selectButton.wasPressedThisFrame)
                    pressed = true;
            if (pressed)
                ToggleScreenMode();
        }

        /// <summary>화면 방식을 바꾸고 모든 플레이어에게 알린다 (브리핑 버튼도 이것을 쓴다)</summary>
        public static void ToggleScreenMode()
        {
            CoopScreen.Toggle();
            foreach (var c in UnitCommander.All)
                c.ShowMessage($"화면 방식: {CoopScreen.CurrentName}");
        }

        void HandleJoins()
        {
            foreach (var pad in Gamepad.all)
            {
                if (IsAssigned(pad))
                    continue;
                if (!pad.buttonSouth.wasPressedThisFrame && !pad.startButton.wasPressedThisFrame)
                    continue;

                bool p1WantsPadFirst = player1Input == Player1Input.Gamepad;
                bool p1Free = gamepad1P != null && gamepad1P.Device == null;
                bool p2Free = gamepad2P != null && gamepad2P.Device == null;

                if (p1WantsPadFirst && p1Free)
                {
                    AssignPlayer1(pad);
                }
                else if (p2Free)
                {
                    // 혼자 시험 중이었다면 마우스는 1P로 돌아간다
                    if (mouseCommander != null && mouseCommander.PlayerIndex == 1)
                        mouseCommander.PlayerIndex = 0;
                    gamepad2P.Assign(pad);
                }
                else if (p1Free)
                {
                    // 2P는 이미 있다 → 이 패드가 1P를 넘겨받는다
                    AssignPlayer1(pad);
                }
            }
        }

        void AssignPlayer1(Gamepad pad)
        {
            if (mouseCommander != null && mouseCommander.enabled)
            {
                mouseCommander.PlayerIndex = 0;
                mouseCommander.enabled = false; // 같은 1P를 두 장치가 동시에 조작하지 않도록
            }
            gamepad1P.Assign(pad);
        }

        /// <summary>1P 패드가 빠졌으면 키보드·마우스가 다시 1P를 맡는다</summary>
        void HandlePad1PLeft()
        {
            if (player1Input != Player1Input.KeyboardMouse)
                return; // 1P를 처음부터 패드로 정했다면 마우스는 쓰지 않는다
            if (mouseCommander == null || mouseCommander.enabled)
                return;
            if (gamepad1P != null && gamepad1P.Device != null)
                return;

            mouseCommander.enabled = true;
            mouseCommander.PlayerIndex = 0;
            mouseCommander.ShowMessage("1P 게임패드가 빠져 키보드·마우스로 돌아왔습니다");
        }

        void HandleSoloSwitch()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.tabKey.wasPressedThisFrame)
                return;
            if (mouseCommander == null || !mouseCommander.enabled)
                return;

            if (gamepad2P != null && gamepad2P.Device != null)
            {
                mouseCommander.ShowMessage("2P 게임패드가 참여 중이라 전환할 수 없습니다");
                return;
            }

            mouseCommander.PlayerIndex = 1 - mouseCommander.PlayerIndex;
            mouseCommander.ShowMessage($"키보드·마우스로 {mouseCommander.PlayerIndex + 1}P 유닛 조작 (혼자 시험용, Tab으로 전환)");
        }

        bool IsAssigned(Gamepad pad) =>
            (gamepad1P != null && gamepad1P.Device == pad) || (gamepad2P != null && gamepad2P.Device == pad);

        string BuildHint()
        {
            bool p1Pad = gamepad1P != null && gamepad1P.Device != null;
            bool p2Pad = gamepad2P != null && gamepad2P.Device != null;
            int freePads = 0;
            foreach (var pad in Gamepad.all)
                if (!IsAssigned(pad))
                    freePads++;

            if (player1Input == Player1Input.Gamepad && !p1Pad)
                return "1P: 게임패드 A 버튼으로 참여";
            if (!p2Pad)
                return Gamepad.all.Count == 0
                    ? "2P: 게임패드를 연결하고 A 버튼으로 참여 (혼자 시험: Tab)"
                    : "2P: 게임패드 A 버튼으로 참여 (혼자 시험: Tab)";
            if (!p1Pad && freePads > 0)
                return "1P도 게임패드로: 다른 게임패드에서 A 버튼";
            return null;
        }
    }
}
