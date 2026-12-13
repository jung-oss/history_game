using UnityEngine;
using UnityEngine.InputSystem;

namespace HistoryGame.Players
{
    /// <summary>
    /// 게임에 쓰지 않는 "일반 HID 조이스틱"을 꺼 둔다.
    ///
    /// Twin USB Joystick 같은 두 패드 어댑터는 Windows에서 두 가지로 동시에 잡힌다.
    ///  - XInput 게임패드 (XInputControllerWindows) ← 게임이 쓰는 것 (Gamepad.all)
    ///  - HID 조이스틱 (HID::Twin USB Joystick)     ← 게임이 쓰지 않음
    /// HID 쪽이 입력을 쉬지 않고 쏟아 내면 Input System이
    /// "Exceeded budget for maximum input event throughput" 경고를 내고 입력을 버린다.
    /// 쓰지 않는 HID 조이스틱을 꺼서 이 경고와 낭비를 막는다. (Gamepad는 건드리지 않는다)
    /// </summary>
    public static class InputDeviceFilter
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitPlayMode() => Init();

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void InitEditor() => Init();
#endif

        static void Init()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onDeviceChange += OnDeviceChange;

            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
                Filter(devices[i]);
        }

        static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
                Filter(device);
        }

        static void Filter(InputDevice device)
        {
            // Joystick이지만 Gamepad가 아닌 장치 = 게임이 쓰지 않는 일반 HID 조이스틱
            if (device is Joystick && device is not Gamepad && device.enabled)
            {
                InputSystem.DisableDevice(device);
                Debug.Log($"쓰지 않는 조이스틱 입력을 껐습니다: {device.displayName} ({device.name}). 게임패드(XInput)는 그대로 씁니다.");
            }
        }
    }
}
