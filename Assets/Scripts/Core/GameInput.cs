using UnityEngine;

namespace NeonRoyale.Core
{
    public static class GameInput
    {
        private const float TriggerThreshold = 0.45f;
        private const float DPadThreshold = 0.45f;
        private const float MenuAxisThreshold = 0.55f;

        private static DigitalState fireState;
        private static DigitalState aimState;
        private static DigitalState jumpState;
        private static DigitalState crouchState;
        private static DigitalState sprintState;
        private static DigitalState interactState;
        private static DigitalState reloadState;
        private static DigitalState inventoryState;
        private static DigitalState pauseState;
        private static DigitalState medkitState;
        private static DigitalState shieldState;
        private static DigitalState speedBoostState;
        private static DigitalState selectedItemState;
        private static DigitalState menuSubmitState;
        private static DigitalState menuPreviousState;
        private static DigitalState menuNextState;

        private static int controllerNameFrame = -1;
        private static bool hasPlayStationController;

        private struct DigitalState
        {
            public bool HasFrame;
            public int Frame;
            public bool Held;
            public bool Down;
            public bool Up;
        }

        public static bool FireHeld
        {
            get
            {
                UpdateState(ref fireState, ReadFireHeld());
                return fireState.Held;
            }
        }

        public static bool FireDown
        {
            get
            {
                UpdateState(ref fireState, ReadFireHeld());
                return fireState.Down;
            }
        }

        public static bool FireUp
        {
            get
            {
                UpdateState(ref fireState, ReadFireHeld());
                return fireState.Up;
            }
        }

        public static bool AimHeld
        {
            get
            {
                UpdateState(ref aimState, ReadAimHeld());
                return aimState.Held;
            }
        }

        public static bool JumpDown
        {
            get
            {
                UpdateState(ref jumpState, ReadJumpHeld());
                return jumpState.Down;
            }
        }

        public static bool CrouchDown
        {
            get
            {
                UpdateState(ref crouchState, ReadCrouchHeld());
                return crouchState.Down;
            }
        }

        public static bool SprintHeld
        {
            get
            {
                UpdateState(ref sprintState, ReadSprintHeld());
                return sprintState.Held;
            }
        }

        public static bool InteractDown
        {
            get
            {
                UpdateState(ref interactState, ReadInteractHeld());
                return interactState.Down;
            }
        }

        public static bool InteractHeld
        {
            get
            {
                UpdateState(ref interactState, ReadInteractHeld());
                return interactState.Held;
            }
        }

        public static bool ReloadDown
        {
            get
            {
                UpdateState(ref reloadState, ReadReloadHeld());
                return reloadState.Down;
            }
        }

        public static bool InventoryToggleDown
        {
            get
            {
                UpdateState(ref inventoryState, ReadInventoryHeld());
                return inventoryState.Down;
            }
        }

        public static bool PauseDown
        {
            get
            {
                UpdateState(ref pauseState, ReadPauseHeld());
                return pauseState.Down;
            }
        }

        public static bool MedkitDown
        {
            get
            {
                UpdateState(ref medkitState, ReadMedkitHeld());
                return medkitState.Down;
            }
        }

        public static bool ShieldDown
        {
            get
            {
                UpdateState(ref shieldState, ReadShieldHeld());
                return shieldState.Down;
            }
        }

        public static bool SpeedBoostDown
        {
            get
            {
                UpdateState(ref speedBoostState, ReadSpeedBoostHeld());
                return speedBoostState.Down;
            }
        }

        public static bool SelectedItemUseDown
        {
            get
            {
                UpdateState(ref selectedItemState, ReadSelectedItemUseHeld());
                return selectedItemState.Down;
            }
        }

        public static bool MenuSubmitDown
        {
            get
            {
                UpdateState(ref menuSubmitState, ReadMenuSubmitHeld());
                return menuSubmitState.Down;
            }
        }

        public static bool MenuPreviousDown
        {
            get
            {
                UpdateState(ref menuPreviousState, ReadMenuPreviousHeld());
                return menuPreviousState.Down;
            }
        }

        public static bool MenuNextDown
        {
            get
            {
                UpdateState(ref menuNextState, ReadMenuNextHeld());
                return menuNextState.Down;
            }
        }

        public static Vector2 ReadMove()
        {
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        }

        public static Vector2 ReadLookStick()
        {
            Vector2 stick = new Vector2(ReadOptionalAxis("AimHorizontal"), ReadOptionalAxis("AimVertical"));
            if (stick.sqrMagnitude > 1f)
            {
                stick.Normalize();
            }

            return stick;
        }

        private static void UpdateState(ref DigitalState state, bool held)
        {
            if (state.HasFrame && state.Frame == Time.frameCount)
            {
                return;
            }

            bool wasHeld = state.Held;
            state.Held = held;
            state.Down = held && !wasHeld;
            state.Up = !held && wasHeld;
            state.Frame = Time.frameCount;
            state.HasFrame = true;
        }

        private static bool ReadFireHeld()
        {
            bool playStation = HasPlayStationController();
            return Input.GetMouseButton(0) ||
                Input.GetKey(KeyCode.LeftControl) ||
                Input.GetKey(KeyCode.JoystickButton5) ||
                (playStation && Input.GetKey(KeyCode.JoystickButton7)) ||
                ReadOptionalAxis("GamepadRightTrigger") > TriggerThreshold ||
                ReadOptionalAxis("GamepadSharedTriggers") < -TriggerThreshold;
        }

        private static bool ReadAimHeld()
        {
            bool playStation = HasPlayStationController();
            return Input.GetMouseButton(1) ||
                Input.GetKey(KeyCode.LeftAlt) ||
                Input.GetKey(KeyCode.JoystickButton4) ||
                (playStation && Input.GetKey(KeyCode.JoystickButton6)) ||
                ReadOptionalAxis("GamepadLeftTrigger") > TriggerThreshold ||
                ReadOptionalAxis("GamepadSharedTriggers") > TriggerThreshold;
        }

        private static bool ReadJumpHeld()
        {
            return Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.JoystickButton0);
        }

        private static bool ReadCrouchHeld()
        {
            return Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.JoystickButton1);
        }

        private static bool ReadSprintHeld()
        {
            bool playStation = HasPlayStationController();
            return Input.GetKey(KeyCode.LeftShift) ||
                (!playStation && Input.GetKey(KeyCode.JoystickButton8)) ||
                (playStation && Input.GetKey(KeyCode.JoystickButton10));
        }

        private static bool ReadInteractHeld()
        {
            return Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.JoystickButton2);
        }

        private static bool ReadReloadHeld()
        {
            return Input.GetKey(KeyCode.R) || Input.GetKey(KeyCode.JoystickButton2);
        }

        private static bool ReadInventoryHeld()
        {
            return Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.I) || Input.GetKey(KeyCode.JoystickButton3);
        }

        private static bool ReadPauseHeld()
        {
            bool playStation = HasPlayStationController();
            return Input.GetKey(KeyCode.Escape) ||
                (!playStation && Input.GetKey(KeyCode.JoystickButton7)) ||
                (playStation && Input.GetKey(KeyCode.JoystickButton9));
        }

        private static bool ReadMedkitHeld()
        {
            return Input.GetKey(KeyCode.Alpha1) ||
                Input.GetKey(KeyCode.Keypad1) ||
                ReadDPadUpHeld();
        }

        private static bool ReadShieldHeld()
        {
            return Input.GetKey(KeyCode.Alpha2) ||
                Input.GetKey(KeyCode.Keypad2) ||
                ReadDPadLeftHeld();
        }

        private static bool ReadSpeedBoostHeld()
        {
            return Input.GetKey(KeyCode.Alpha3) ||
                Input.GetKey(KeyCode.Keypad3) ||
                ReadDPadRightHeld();
        }

        private static bool ReadSelectedItemUseHeld()
        {
            return Input.GetKey(KeyCode.E) ||
                Input.GetKey(KeyCode.Return) ||
                Input.GetKey(KeyCode.KeypadEnter) ||
                Input.GetKey(KeyCode.Space) ||
                Input.GetKey(KeyCode.JoystickButton0);
        }

        private static bool ReadMenuSubmitHeld()
        {
            return Input.GetKey(KeyCode.Return) ||
                Input.GetKey(KeyCode.KeypadEnter) ||
                Input.GetKey(KeyCode.Space) ||
                Input.GetKey(KeyCode.JoystickButton0);
        }

        private static bool ReadMenuPreviousHeld()
        {
            return Input.GetKey(KeyCode.LeftArrow) ||
                ReadDPadLeftHeld() ||
                Input.GetAxisRaw("Horizontal") < -MenuAxisThreshold ||
                Input.GetKey(KeyCode.JoystickButton4);
        }

        private static bool ReadMenuNextHeld()
        {
            return Input.GetKey(KeyCode.RightArrow) ||
                ReadDPadRightHeld() ||
                Input.GetAxisRaw("Horizontal") > MenuAxisThreshold ||
                Input.GetKey(KeyCode.JoystickButton5);
        }

        private static bool ReadDPadUpHeld()
        {
            return ReadOptionalAxis("GamepadDPadVertical") > DPadThreshold ||
                Input.GetKey(KeyCode.JoystickButton13);
        }

        private static bool ReadDPadLeftHeld()
        {
            return ReadOptionalAxis("GamepadDPadHorizontal") < -DPadThreshold ||
                Input.GetKey(KeyCode.JoystickButton11);
        }

        private static bool ReadDPadRightHeld()
        {
            return ReadOptionalAxis("GamepadDPadHorizontal") > DPadThreshold ||
                Input.GetKey(KeyCode.JoystickButton12);
        }

        private static float ReadOptionalAxis(string axisName)
        {
            try
            {
                return Input.GetAxis(axisName);
            }
            catch (System.ArgumentException)
            {
                return 0f;
            }
        }

        private static bool HasPlayStationController()
        {
            if (controllerNameFrame == Time.frameCount)
            {
                return hasPlayStationController;
            }

            controllerNameFrame = Time.frameCount;
            hasPlayStationController = false;
            string[] names = Input.GetJoystickNames();
            for (int i = 0; i < names.Length; i++)
            {
                string controllerName = names[i];
                if (string.IsNullOrEmpty(controllerName))
                {
                    continue;
                }

                string normalized = controllerName.ToLowerInvariant();
                if (normalized.Contains("playstation") ||
                    normalized.Contains("dualshock") ||
                    normalized.Contains("dualsense") ||
                    normalized.Contains("wireless controller"))
                {
                    hasPlayStationController = true;
                    break;
                }
            }

            return hasPlayStationController;
        }
    }
}
