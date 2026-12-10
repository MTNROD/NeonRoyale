using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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
        private static DigitalState activeAbilityState;
        private static DigitalState selectedItemState;
        private static DigitalState menuSubmitState;
        private static DigitalState menuPreviousState;
        private static DigitalState menuNextState;
        private static DigitalState menuUpState;
        private static DigitalState menuDownState;
        private static DigitalState menuCancelState;
        private static DigitalState inventorySlotPreviousState;
        private static DigitalState inventorySlotNextState;
        private static DigitalState inventorySlotUpState;
        private static DigitalState inventorySlotDownState;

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

        public static bool JumpHeld
        {
            get
            {
                UpdateState(ref jumpState, ReadJumpHeld());
                return jumpState.Held;
            }
        }

        public static bool JumpUp
        {
            get
            {
                UpdateState(ref jumpState, ReadJumpHeld());
                return jumpState.Up;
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

        public static bool SprintDown
        {
            get
            {
                UpdateState(ref sprintState, ReadSprintHeld());
                return sprintState.Down;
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

        public static bool ActiveAbilityDown
        {
            get
            {
                UpdateState(ref activeAbilityState, ReadActiveAbilityHeld());
                return activeAbilityState.Down;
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

        public static bool SelectedItemUseHeld
        {
            get
            {
                UpdateState(ref selectedItemState, ReadSelectedItemUseHeld());
                return selectedItemState.Held;
            }
        }

        public static bool SelectedItemUseUp
        {
            get
            {
                UpdateState(ref selectedItemState, ReadSelectedItemUseHeld());
                return selectedItemState.Up;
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

        public static bool MenuUpDown
        {
            get
            {
                UpdateState(ref menuUpState, ReadMenuUpHeld());
                return menuUpState.Down;
            }
        }

        public static bool MenuDownDown
        {
            get
            {
                UpdateState(ref menuDownState, ReadMenuDownHeld());
                return menuDownState.Down;
            }
        }

        public static bool MenuCancelDown
        {
            get
            {
                UpdateState(ref menuCancelState, ReadMenuCancelHeld());
                return menuCancelState.Down;
            }
        }

        public static bool InventorySlotPreviousDown
        {
            get
            {
                UpdateState(ref inventorySlotPreviousState, ReadInventorySlotPreviousHeld());
                return inventorySlotPreviousState.Down;
            }
        }

        public static bool InventorySlotNextDown
        {
            get
            {
                UpdateState(ref inventorySlotNextState, ReadInventorySlotNextHeld());
                return inventorySlotNextState.Down;
            }
        }

        public static bool InventorySlotUpDown
        {
            get
            {
                UpdateState(ref inventorySlotUpState, ReadInventorySlotUpHeld());
                return inventorySlotUpState.Down;
            }
        }

        public static bool InventorySlotDownDown
        {
            get
            {
                UpdateState(ref inventorySlotDownState, ReadInventorySlotDownHeld());
                return inventorySlotDownState.Down;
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

        public static Vector2 ReadMenuPointer()
        {
            Vector2 stick = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                stick = gamepad.leftStick.ReadValue();
            }
#endif

            if (stick.sqrMagnitude > 1f)
            {
                stick.Normalize();
            }

            return stick;
        }

        public static void ConsumeGameplayInput()
        {
            PrimeState(ref fireState, ReadFireHeld());
            PrimeState(ref aimState, ReadAimHeld());
            PrimeState(ref jumpState, ReadJumpHeld());
            PrimeState(ref crouchState, ReadCrouchHeld());
            PrimeState(ref sprintState, ReadSprintHeld());
            PrimeState(ref interactState, ReadInteractHeld());
            PrimeState(ref reloadState, ReadReloadHeld());
            PrimeState(ref inventoryState, ReadInventoryHeld());
            PrimeState(ref medkitState, ReadMedkitHeld());
            PrimeState(ref shieldState, ReadShieldHeld());
            PrimeState(ref speedBoostState, ReadSpeedBoostHeld());
            PrimeState(ref activeAbilityState, ReadActiveAbilityHeld());
            PrimeState(ref selectedItemState, ReadSelectedItemUseHeld());
        }

        public static void ConsumeMenuInput()
        {
            PrimeState(ref pauseState, ReadPauseHeld());
            PrimeState(ref menuSubmitState, ReadMenuSubmitHeld());
            PrimeState(ref menuCancelState, ReadMenuCancelHeld());
            PrimeState(ref menuPreviousState, ReadMenuPreviousHeld());
            PrimeState(ref menuNextState, ReadMenuNextHeld());
            PrimeState(ref menuUpState, ReadMenuUpHeld());
            PrimeState(ref menuDownState, ReadMenuDownHeld());
            PrimeState(ref inventorySlotPreviousState, ReadInventorySlotPreviousHeld());
            PrimeState(ref inventorySlotNextState, ReadInventorySlotNextHeld());
            PrimeState(ref inventorySlotUpState, ReadInventorySlotUpHeld());
            PrimeState(ref inventorySlotDownState, ReadInventorySlotDownHeld());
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

        private static void PrimeState(ref DigitalState state, bool held)
        {
            state.Held = held;
            state.Down = false;
            state.Up = false;
            state.Frame = Time.frameCount;
            state.HasFrame = true;
        }

        private static bool ReadFireHeld()
        {
            if (Input.GetMouseButton(0) || Input.GetKey(KeyCode.LeftControl))
            {
                return true;
            }

#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                return gamepad.rightTrigger.ReadValue() > TriggerThreshold ||
                    gamepad.rightShoulder.isPressed;
            }
#endif

            bool playStation = HasPlayStationController();
            return Input.GetKey(KeyCode.JoystickButton5) ||
                (playStation && Input.GetKey(KeyCode.JoystickButton7)) ||
                ReadOptionalAxis("GamepadRightTrigger") > TriggerThreshold ||
                ReadOptionalAxis("GamepadSharedTriggers") > TriggerThreshold;
        }

        private static bool ReadAimHeld()
        {
            if (Input.GetMouseButton(1) || Input.GetKey(KeyCode.LeftAlt))
            {
                return true;
            }

#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                return gamepad.leftTrigger.ReadValue() > TriggerThreshold;
            }
#endif

            bool playStation = HasPlayStationController();
            return (playStation && Input.GetKey(KeyCode.JoystickButton6)) ||
                ReadOptionalAxis("GamepadLeftTrigger") > TriggerThreshold ||
                ReadOptionalAxis("GamepadSharedTriggers") < -TriggerThreshold;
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

        private static bool ReadActiveAbilityHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.leftShoulder.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.Q) ||
                Input.GetKey(KeyCode.JoystickButton4);
        }

        private static bool ReadSelectedItemUseHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonSouth.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.E) ||
                Input.GetKey(KeyCode.Return) ||
                Input.GetKey(KeyCode.KeypadEnter) ||
                Input.GetKey(KeyCode.Space) ||
                Input.GetKey(KeyCode.JoystickButton0);
        }

        private static bool ReadMenuSubmitHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonSouth.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.Return) ||
                Input.GetKey(KeyCode.KeypadEnter) ||
                Input.GetKey(KeyCode.Space) ||
                Input.GetKey(KeyCode.JoystickButton0);
        }

        private static bool ReadMenuPreviousHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null &&
                (gamepad.dpad.left.isPressed ||
                gamepad.leftShoulder.isPressed))
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.LeftArrow) ||
                Input.GetKey(KeyCode.A) ||
                ReadDPadLeftHeld() ||
                Input.GetKey(KeyCode.JoystickButton4);
        }

        private static bool ReadMenuNextHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null &&
                (gamepad.dpad.right.isPressed ||
                gamepad.rightShoulder.isPressed))
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.RightArrow) ||
                Input.GetKey(KeyCode.D) ||
                ReadDPadRightHeld() ||
                Input.GetKey(KeyCode.JoystickButton5);
        }

        private static bool ReadMenuUpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.up.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.UpArrow) ||
                Input.GetKey(KeyCode.W) ||
                ReadDPadUpHeld();
        }

        private static bool ReadMenuDownHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.down.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.S) ||
                ReadDPadDownHeld();
        }

        private static bool ReadMenuCancelHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonEast.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.Escape) ||
                Input.GetKey(KeyCode.Backspace) ||
                Input.GetKey(KeyCode.JoystickButton1);
        }

        private static bool ReadInventorySlotPreviousHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && (gamepad.dpad.left.isPressed || gamepad.leftShoulder.isPressed))
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.LeftArrow) ||
                Input.GetKey(KeyCode.A) ||
                ReadDPadLeftHeld() ||
                Input.GetKey(KeyCode.JoystickButton4);
        }

        private static bool ReadInventorySlotNextHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && (gamepad.dpad.right.isPressed || gamepad.rightShoulder.isPressed))
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.RightArrow) ||
                Input.GetKey(KeyCode.D) ||
                ReadDPadRightHeld() ||
                Input.GetKey(KeyCode.JoystickButton5);
        }

        private static bool ReadInventorySlotUpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.up.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.UpArrow) ||
                Input.GetKey(KeyCode.W) ||
                ReadDPadUpHeld();
        }

        private static bool ReadInventorySlotDownHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.down.isPressed)
            {
                return true;
            }
#endif

            return Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.S) ||
                ReadDPadDownHeld();
        }

        private static bool ReadDPadUpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.up.isPressed)
            {
                return true;
            }
#endif

            return ReadOptionalAxis("GamepadDPadVertical") > DPadThreshold ||
                Input.GetKey(KeyCode.JoystickButton13);
        }

        private static bool ReadDPadDownHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.down.isPressed)
            {
                return true;
            }
#endif

            return ReadOptionalAxis("GamepadDPadVertical") < -DPadThreshold ||
                Input.GetKey(KeyCode.JoystickButton14);
        }

        private static bool ReadDPadLeftHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.left.isPressed)
            {
                return true;
            }
#endif

            return ReadOptionalAxis("GamepadDPadHorizontal") < -DPadThreshold ||
                Input.GetKey(KeyCode.JoystickButton11);
        }

        private static bool ReadDPadRightHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.dpad.right.isPressed)
            {
                return true;
            }
#endif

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
