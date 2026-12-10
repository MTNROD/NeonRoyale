using System;
using System.Globalization;
using System.IO;
using NeonRoyale.AI;
using NeonRoyale.Core;
using NeonRoyale.Player;
using NeonRoyale.World;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    internal static class PandaTraversalPlayModeTest
    {
        private const string MarkerPath = "Temp/TestPandaTraversal.request";
        private const string RuntimeLogPath = "Temp/NeonRoyalePandaTraversal.log";
        private const string ActiveKey = "NeonRoyale.PandaTraversal.Active";
        private const string EnteredKey = "NeonRoyale.PandaTraversal.Entered";
        private const string StartTimeKey = "NeonRoyale.PandaTraversal.StartTime";
        private const string PreviousModeKey = "NeonRoyale.PandaTraversal.PreviousMode";
        private const double TimeoutSeconds = 18d;
        private static readonly Vector3 TestOrigin = new Vector3(10000f, 100f, 10000f);

        private enum ProbePhase
        {
            SettleStepOver,
            TraverseStepOver,
            SettleVault,
            TraverseVault,
            SettleMantle,
            TraverseMantle,
            Complete
        }

        private static CharacterController controller;
        private static CharacterTraversalController traversal;
        private static TrainingTraversalCourse course;
        private static ProbePhase phase;
        private static float phaseStartTime;
        private static int lastFrame;
        private static Vector3 previousPosition;
        private static Vector3 expectedEnd;
        private static Vector3 scenarioStart;
        private static float maximumFrameTravel;
        private static float stepDistance;
        private static float vaultDistance;
        private static float mantleDistance;

        static PandaTraversalPlayModeTest()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Neon Royale/Characters/Unity AI/Test Panda Traversal In Play Mode")]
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
                WriteResult($"FAIL: Traversal probe timed out in phase {phase}.");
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
                : "FAIL: Traversal probe exited without a result.";
            CharacterSelectionState.SelectedMatchMode =
                (MatchMode)SessionState.GetInt(PreviousModeKey, (int)MatchMode.MiniRoyaleWithBots);
            SessionState.EraseBool(ActiveKey);
            SessionState.EraseBool(EnteredKey);
            SessionState.EraseString(StartTimeKey);
            SessionState.EraseInt(PreviousModeKey);
            if (result.StartsWith("PASS", StringComparison.Ordinal))
            {
                Debug.Log("Panda traversal Play Mode test passed. " + result);
            }
            else
            {
                Debug.LogError("Panda traversal Play Mode test failed. " + result);
            }
        }

        private static void ResetState()
        {
            controller = null;
            traversal = null;
            course = null;
            phase = ProbePhase.SettleStepOver;
            phaseStartTime = 0f;
            lastFrame = -1;
            previousPosition = Vector3.zero;
            expectedEnd = Vector3.zero;
            scenarioStart = Vector3.zero;
            maximumFrameTravel = 0f;
            stepDistance = 0f;
            vaultDistance = 0f;
            mantleDistance = 0f;
        }

        private static void CreateProbe()
        {
            SessionState.SetInt(PreviousModeKey, (int)CharacterSelectionState.SelectedMatchMode);
            CharacterSelectionState.SelectedMatchMode = MatchMode.Training;
            course = TrainingTraversalCourse.EnsureForCurrentMode();
            if (course == null)
            {
                WriteResult("FAIL: The training traversal course was not created in Training mode.");
                return;
            }

            course.transform.position = TestOrigin;
            foreach (Renderer renderer in course.GetComponentsInChildren<Renderer>())
            {
                renderer.enabled = false;
            }

            CreateBox(
                "Panda Traversal Floor",
                TestOrigin + new Vector3(0f, -0.1f, 0f),
                new Vector3(8f, 0.2f, 20f));

            GameObject probe = new GameObject("Panda Traversal Physics Probe");
            controller = probe.AddComponent<CharacterController>();
            controller.height = 1.75f;
            controller.radius = 0.38f;
            controller.center = new Vector3(0f, 0.875f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.025f;
            SimpleBattleBot bot = probe.AddComponent<SimpleBattleBot>();
            traversal = probe.GetComponent<CharacterTraversalController>();
            bot.enabled = false;
            if (traversal == null)
            {
                WriteResult("FAIL: SimpleBattleBot did not install CharacterTraversalController in Awake.");
                return;
            }
            PrepareScenario(new Vector3(0f, 0.025f, -6.35f), ProbePhase.SettleStepOver);
        }

        private static void CreateBox(string name, Vector3 position, Vector3 scale)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = position;
            box.transform.localScale = scale;
            Renderer renderer = box.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        private static void PrepareScenario(Vector3 localPosition, ProbePhase settlePhase)
        {
            controller.enabled = false;
            controller.transform.SetPositionAndRotation(
                TestOrigin + localPosition,
                Quaternion.identity);
            controller.enabled = true;
            Physics.SyncTransforms();
            previousPosition = controller.transform.position;
            scenarioStart = controller.transform.position;
            phase = settlePhase;
            phaseStartTime = Time.time;
        }

        private static void StepProbe()
        {
            if (controller == null || traversal == null)
            {
                WriteResult("FAIL: Traversal probe lost its CharacterController or traversal component.");
                return;
            }

            float frameTravel = Vector3.Distance(controller.transform.position, previousPosition);
            maximumFrameTravel = Mathf.Max(maximumFrameTravel, frameTravel);
            previousPosition = controller.transform.position;
            float phaseAge = Time.time - phaseStartTime;

            switch (phase)
            {
                case ProbePhase.SettleStepOver:
                    SettleAndStart(
                        phaseAge,
                        CharacterTraversalKind.StepOver,
                        1.2f,
                        false,
                        ProbePhase.TraverseStepOver);
                    break;

                case ProbePhase.TraverseStepOver:
                    if (!traversal.IsTraversing)
                    {
                        stepDistance = MeasureCompletion(CharacterTraversalKind.StepOver);
                        if (stepDistance < 0f)
                            return;
                        PrepareScenario(new Vector3(0f, 0.025f, -1.65f), ProbePhase.SettleVault);
                    }
                    break;

                case ProbePhase.SettleVault:
                    SettleAndStart(
                        phaseAge,
                        CharacterTraversalKind.Vault,
                        6.2f,
                        false,
                        ProbePhase.TraverseVault);
                    break;

                case ProbePhase.TraverseVault:
                    if (!traversal.IsTraversing)
                    {
                        vaultDistance = MeasureCompletion(CharacterTraversalKind.Vault);
                        if (vaultDistance < 0f)
                            return;
                        PrepareScenario(new Vector3(0f, 0.025f, 3.15f), ProbePhase.SettleMantle);
                    }
                    break;

                case ProbePhase.SettleMantle:
                    SettleAndStart(
                        phaseAge,
                        CharacterTraversalKind.Mantle,
                        1f,
                        true,
                        ProbePhase.TraverseMantle);
                    break;

                case ProbePhase.TraverseMantle:
                    if (!traversal.IsTraversing)
                    {
                        mantleDistance = MeasureCompletion(CharacterTraversalKind.Mantle);
                        if (mantleDistance < 0f)
                            return;
                        phase = ProbePhase.Complete;
                        FinishProbe();
                    }
                    break;
            }
        }

        private static void SettleAndStart(
            float phaseAge,
            CharacterTraversalKind expectedKind,
            float speed,
            bool explicitRequest,
            ProbePhase traversalPhase)
        {
            controller.Move(Vector3.down * 0.025f);
            if (phaseAge < 0.28f || !controller.isGrounded)
            {
                return;
            }

            if (!traversal.TryStart(Vector3.forward, speed, explicitRequest))
            {
                WriteResult(
                    $"FAIL: {expectedKind} did not start: {traversal.LastFailureReason}");
                return;
            }

            if (traversal.ActiveKind != expectedKind)
            {
                WriteResult(
                    $"FAIL: Expected {expectedKind} but classified {traversal.ActiveKind}.");
                return;
            }

            expectedEnd = traversal.EndPosition;
            phase = traversalPhase;
            phaseStartTime = Time.time;
            previousPosition = controller.transform.position;
        }

        private static float MeasureCompletion(CharacterTraversalKind expectedKind)
        {
            int count = expectedKind == CharacterTraversalKind.StepOver
                ? traversal.StepOverCount
                : expectedKind == CharacterTraversalKind.Vault
                    ? traversal.VaultCount
                    : traversal.MantleCount;
            float endpointError = Vector3.Distance(controller.transform.position, expectedEnd);
            float distance = Vector3.ProjectOnPlane(
                controller.transform.position - scenarioStart,
                Vector3.up).magnitude;
            if (count != 1)
            {
                WriteResult($"FAIL: {expectedKind} execution count is {count}; expected 1.");
                return -1f;
            }

            if (endpointError > 0.055f)
            {
                WriteResult($"FAIL: {expectedKind} endpoint error is {Format(endpointError)} m.");
                return -1f;
            }

            return distance;
        }

        private static void FinishProbe()
        {
            bool distancesReady = stepDistance >= 1.25f
                && vaultDistance >= 1.25f
                && mantleDistance >= 0.6f;
            bool smoothMovementReady = maximumFrameTravel <= 0.34f;
            bool countsReady = traversal.StepOverCount == 1
                && traversal.VaultCount == 1
                && traversal.MantleCount == 1;
            string metrics =
                $"step={Format(stepDistance)}m, vault={Format(vaultDistance)}m, " +
                $"mantle={Format(mantleDistance)}m, maxFrame={Format(maximumFrameTravel)}m, " +
                $"counts={traversal.StepOverCount}/{traversal.VaultCount}/{traversal.MantleCount}";
            WriteResult(distancesReady && smoothMovementReady && countsReady
                ? "PASS: " + metrics
                : "FAIL: Traversal mechanics did not satisfy all thresholds. " + metrics);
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
