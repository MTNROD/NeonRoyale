using System;
using System.Globalization;
using System.IO;
using NeonRoyale.Player;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    internal static class PandaJumpResponsivenessPlayModeTest
    {
        private const string MarkerPath = "Temp/TestPandaJumpResponsiveness.request";
        private const string RuntimeLogPath = "Temp/NeonRoyalePandaJumpResponsiveness.log";
        private const string ActiveKey = "NeonRoyale.PandaJumpResponsiveness.Active";
        private const string EnteredKey = "NeonRoyale.PandaJumpResponsiveness.Entered";
        private const string StartTimeKey = "NeonRoyale.PandaJumpResponsiveness.StartTime";
        private const string ProbeName = "Panda Responsive Jump Physics Probe";
        private const double TimeoutSeconds = 22d;

        private enum ProbePhase
        {
            Settle,
            FullJumpHold,
            FullJumpLand,
            ShortJumpSettle,
            ShortJumpHold,
            ShortJumpLand,
            CoyoteSettle,
            CoyoteWait,
            CoyoteHold,
            CoyoteLand,
            BufferTeleport,
            BufferFall,
            BufferJumpLand,
            HighFallSettle,
            HighFallTeleport,
            HighFallLand,
            HighFallRecovery,
            Complete
        }

        private static ThirdPersonMotor motor;
        private static CharacterController controller;
        private static Collider upperFloorCollider;
        private static ProbePhase phase;
        private static float phaseStartTime;
        private static int lastFrame;
        private static float fullJumpHeight;
        private static float fullJumpAirtime;
        private static float fullJumpLandingSeverity;
        private static float fullJumpLandingRecoveryDuration;
        private static LandingRecoveryKind fullJumpLandingRecoveryKind;
        private static float shortJumpHeight;
        private static float shortJumpAirtime;
        private static float highFallDropHeight;
        private static float highFallImpactSpeed;
        private static float highFallSeverity;
        private static float highFallRecoveryDuration;
        private static LandingRecoveryKind highFallRecoveryKind;
        private static bool bufferRequested;

        static PandaJumpResponsivenessPlayModeTest()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Neon Royale/Characters/Unity AI/Test Panda Responsive Jump In Play Mode")]
        private static void RunFromMenu()
        {
            Begin();
        }

        private static void Poll()
        {
            if (File.Exists(MarkerPath)
                && !EditorApplication.isCompiling
                && !EditorApplication.isUpdating
                && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                File.Delete(MarkerPath);
                Begin();
                return;
            }

            if (!SessionState.GetBool(ActiveKey, false) || !EditorApplication.isPlaying)
            {
                return;
            }

            DateTime started = ReadStartTime();
            if (!File.Exists(RuntimeLogPath)
                && (DateTime.UtcNow - started).TotalSeconds >= TimeoutSeconds)
            {
                WriteResult("FAIL: Responsive jump probe timed out in phase " + phase + ".");
            }

            if (File.Exists(RuntimeLogPath))
            {
                EditorApplication.ExitPlaymode();
                return;
            }

            if (Time.frameCount == lastFrame)
            {
                return;
            }

            lastFrame = Time.frameCount;
            StepProbe();
        }

        private static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (File.Exists(RuntimeLogPath))
            {
                File.Delete(RuntimeLogPath);
            }

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(EnteredKey, false);
            SessionState.SetString(StartTimeKey, DateTime.UtcNow.ToString("O"));
            ResetState();
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(ActiveKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                SessionState.SetBool(EnteredKey, true);
                SessionState.SetString(StartTimeKey, DateTime.UtcNow.ToString("O"));
                Application.runInBackground = true;
                Time.timeScale = 1f;
                ResetState();
                CreateProbe();
                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode
                || !SessionState.GetBool(EnteredKey, false))
            {
                return;
            }

            string result = File.Exists(RuntimeLogPath)
                ? File.ReadAllText(RuntimeLogPath).Trim()
                : "FAIL: Responsive jump probe exited without a result.";
            SessionState.EraseBool(ActiveKey);
            SessionState.EraseBool(EnteredKey);
            SessionState.EraseString(StartTimeKey);
            if (result.StartsWith("PASS", StringComparison.Ordinal))
            {
                Debug.Log("Panda responsive jump Play Mode test passed. " + result);
            }
            else
            {
                Debug.LogError("Panda responsive jump Play Mode test failed. " + result);
            }
        }

        private static void ResetState()
        {
            motor = null;
            controller = null;
            upperFloorCollider = null;
            phase = ProbePhase.Settle;
            phaseStartTime = 0f;
            lastFrame = -1;
            fullJumpHeight = 0f;
            fullJumpAirtime = 0f;
            fullJumpLandingSeverity = 0f;
            fullJumpLandingRecoveryDuration = 0f;
            fullJumpLandingRecoveryKind = LandingRecoveryKind.None;
            shortJumpHeight = 0f;
            shortJumpAirtime = 0f;
            highFallDropHeight = 0f;
            highFallImpactSpeed = 0f;
            highFallSeverity = 0f;
            highFallRecoveryDuration = 0f;
            highFallRecoveryKind = LandingRecoveryKind.None;
            bufferRequested = false;
        }

        private static void CreateProbe()
        {
            upperFloorCollider = CreateFloor(
                "Panda Responsive Jump Upper Floor",
                new Vector3(0f, -0.1f, 0f),
                new Vector3(8f, 0.2f, 8f));
            CreateFloor(
                "Panda Responsive Jump Safety Floor",
                new Vector3(0f, -1.6f, 0f),
                new Vector3(8f, 0.2f, 8f));

            GameObject probe = new GameObject(ProbeName);
            probe.transform.position = new Vector3(0f, 0.04f, 0f);
            controller = probe.AddComponent<CharacterController>();
            controller.height = 1.75f;
            controller.radius = 0.38f;
            controller.center = new Vector3(0f, 0.875f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.025f;
            motor = probe.AddComponent<ThirdPersonMotor>();
            EnterPhase(ProbePhase.Settle);
        }

        private static Collider CreateFloor(string name, Vector3 position, Vector3 scale)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = name;
            floor.transform.position = position;
            floor.transform.localScale = scale;
            Renderer renderer = floor.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }

            return floor.GetComponent<Collider>();
        }

        private static void StepProbe()
        {
            if (motor == null || controller == null)
            {
                WriteResult("FAIL: Responsive jump probe lost its motor or CharacterController.");
                return;
            }

            float phaseAge = Time.time - phaseStartTime;
            switch (phase)
            {
                case ProbePhase.Settle:
                    if (phaseAge >= 0.25f && motor.IsGrounded)
                    {
                        motor.RequestJump();
                        EnterPhase(ProbePhase.FullJumpHold);
                    }
                    break;

                case ProbePhase.FullJumpHold:
                    if (phaseAge >= 0.32f)
                    {
                        motor.ReleaseJump();
                        EnterPhase(ProbePhase.FullJumpLand);
                    }
                    break;

                case ProbePhase.FullJumpLand:
                    if (motor.CompletedJumpCount >= 1 && motor.IsGrounded)
                    {
                        fullJumpHeight = motor.LastJumpPeakHeight;
                        fullJumpAirtime = motor.LastJumpAirtime;
                        fullJumpLandingSeverity = motor.LastLandingRecoverySeverity;
                        fullJumpLandingRecoveryDuration = motor.LastLandingRecoveryDuration;
                        fullJumpLandingRecoveryKind = motor.LastLandingRecoveryKind;
                        EnterPhase(ProbePhase.ShortJumpSettle);
                    }
                    break;

                case ProbePhase.ShortJumpSettle:
                    if (phaseAge >= 0.18f && motor.IsGrounded)
                    {
                        motor.RequestJump();
                        EnterPhase(ProbePhase.ShortJumpHold);
                    }
                    break;

                case ProbePhase.ShortJumpHold:
                    if (phaseAge >= 0.085f)
                    {
                        motor.ReleaseJump();
                        EnterPhase(ProbePhase.ShortJumpLand);
                    }
                    break;

                case ProbePhase.ShortJumpLand:
                    if (motor.CompletedJumpCount >= 2 && motor.IsGrounded)
                    {
                        shortJumpHeight = motor.LastJumpPeakHeight;
                        shortJumpAirtime = motor.LastJumpAirtime;
                        EnterPhase(ProbePhase.CoyoteSettle);
                    }
                    break;

                case ProbePhase.CoyoteSettle:
                    if (phaseAge >= 0.18f && motor.IsGrounded)
                    {
                        upperFloorCollider.enabled = false;
                        EnterPhase(ProbePhase.CoyoteWait);
                    }
                    break;

                case ProbePhase.CoyoteWait:
                    if (phaseAge >= 0.065f && !motor.IsGrounded)
                    {
                        motor.RequestJump();
                        EnterPhase(ProbePhase.CoyoteHold);
                    }
                    break;

                case ProbePhase.CoyoteHold:
                    if (phaseAge >= 0.26f)
                    {
                        motor.ReleaseJump();
                        EnterPhase(ProbePhase.CoyoteLand);
                    }
                    break;

                case ProbePhase.CoyoteLand:
                    if (motor.CompletedJumpCount >= 3 && motor.IsGrounded)
                    {
                        EnterPhase(ProbePhase.BufferTeleport);
                    }
                    break;

                case ProbePhase.BufferTeleport:
                    if (phaseAge >= 0.16f)
                    {
                        upperFloorCollider.enabled = true;
                        controller.enabled = false;
                        controller.transform.position = new Vector3(0f, 1.8f, 0f);
                        controller.enabled = true;
                        EnterPhase(ProbePhase.BufferFall);
                    }
                    break;

                case ProbePhase.BufferFall:
                    if (!bufferRequested
                        && phaseAge >= 0.18f
                        && !motor.IsGrounded
                        && controller.transform.position.y <= 0.8f)
                    {
                        bufferRequested = true;
                        motor.RequestJump();
                        motor.ReleaseJump();
                    }

                    if (motor.BufferedJumpCount >= 1 && motor.StartedJumpCount >= 4)
                    {
                        EnterPhase(ProbePhase.BufferJumpLand);
                    }
                    break;

                case ProbePhase.BufferJumpLand:
                    if (motor.CompletedJumpCount >= 4 && motor.IsGrounded)
                    {
                        EnterPhase(ProbePhase.HighFallSettle);
                    }
                    break;

                case ProbePhase.HighFallSettle:
                    if (phaseAge >= 0.16f && motor.IsGrounded && !motor.IsInLandingRecovery)
                    {
                        EnterPhase(ProbePhase.HighFallTeleport);
                    }
                    break;

                case ProbePhase.HighFallTeleport:
                    controller.enabled = false;
                    controller.transform.position = new Vector3(0f, 4.2f, 0f);
                    controller.enabled = true;
                    EnterPhase(ProbePhase.HighFallLand);
                    break;

                case ProbePhase.HighFallLand:
                    if (motor.IsGrounded
                        && motor.IsInLandingRecovery
                        && motor.LastLandingDropHeight >= 2f)
                    {
                        highFallDropHeight = motor.LastLandingDropHeight;
                        highFallImpactSpeed = motor.LastLandingSpeed;
                        highFallSeverity = motor.LastLandingRecoverySeverity;
                        highFallRecoveryDuration = motor.LastLandingRecoveryDuration;
                        highFallRecoveryKind = motor.LastLandingRecoveryKind;
                        EnterPhase(ProbePhase.HighFallRecovery);
                    }
                    break;

                case ProbePhase.HighFallRecovery:
                    if (phaseAge >= 0.1f && !motor.IsInLandingRecovery)
                    {
                        EnterPhase(ProbePhase.Complete);
                        FinishProbe();
                    }
                    break;
            }
        }

        private static void FinishProbe()
        {
            bool heightDifferenceReady = fullJumpHeight >= 0.9f
                && shortJumpHeight >= 0.18f
                && fullJumpHeight >= shortJumpHeight + 0.28f;
            bool airtimeDifferenceReady = fullJumpAirtime >= shortJumpAirtime + 0.08f;
            bool coyoteReady = motor.CoyoteJumpCount >= 1;
            bool bufferReady = motor.BufferedJumpCount >= 1
                && motor.LastJumpUsedBufferedInput;
            bool countReady = motor.StartedJumpCount >= 4
                && motor.CompletedJumpCount >= 4;
            bool airControlReady = motor.HasObservedAscentAirControl
                && motor.HasObservedApexAirControl
                && motor.HasObservedFallAirControl;
            bool normalLandingReady = fullJumpLandingSeverity < 0.28f
                && fullJumpLandingRecoveryDuration < 0.16f
                && fullJumpLandingRecoveryKind == LandingRecoveryKind.Soft;
            bool highFallReady = highFallDropHeight >= 3f
                && highFallImpactSpeed >= 10f
                && highFallSeverity >= 0.55f
                && highFallRecoveryDuration >= 0.2f
                && highFallRecoveryKind == LandingRecoveryKind.Braced;
            string metrics =
                $"fullHeight={Format(fullJumpHeight)}m, shortHeight={Format(shortJumpHeight)}m, " +
                $"fullAirtime={Format(fullJumpAirtime)}s, shortAirtime={Format(shortJumpAirtime)}s, " +
                $"normalLanding={Format(fullJumpLandingSeverity)}/{Format(fullJumpLandingRecoveryDuration)}s/{fullJumpLandingRecoveryKind}, " +
                $"started={motor.StartedJumpCount}, completed={motor.CompletedJumpCount}, " +
                $"coyoteJumps={motor.CoyoteJumpCount}, bufferedJumps={motor.BufferedJumpCount}, " +
                $"lastBuffered={motor.LastJumpUsedBufferedInput}, " +
                $"airPhases={motor.HasObservedAscentAirControl}/{motor.HasObservedApexAirControl}/{motor.HasObservedFallAirControl}, " +
                $"highFall={Format(highFallDropHeight)}m@{Format(highFallImpactSpeed)}mps, " +
                $"severity={Format(highFallSeverity)}, recovery={Format(highFallRecoveryDuration)}s/{highFallRecoveryKind}";
            bool passed = heightDifferenceReady
                && airtimeDifferenceReady
                && coyoteReady
                && bufferReady
                && countReady
                && airControlReady
                && normalLandingReady
                && highFallReady;
            WriteResult(passed
                ? "PASS: " + metrics
                : "FAIL: Responsive jump mechanics did not satisfy all physical thresholds. " + metrics);
        }

        private static void EnterPhase(ProbePhase next)
        {
            phase = next;
            phaseStartTime = Time.time;
        }

        private static DateTime ReadStartTime()
        {
            string value = SessionState.GetString(StartTimeKey, string.Empty);
            return DateTime.TryParse(value, null, DateTimeStyles.RoundtripKind, out DateTime result)
                ? result
                : DateTime.UtcNow;
        }

        private static string Format(float value)
        {
            return value.ToString("0.000", CultureInfo.InvariantCulture);
        }

        private static void WriteResult(string result)
        {
            if (!File.Exists(RuntimeLogPath))
            {
                File.WriteAllText(RuntimeLogPath, result + Environment.NewLine);
            }
        }
    }
}
