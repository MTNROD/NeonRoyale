using System;
using System.Globalization;
using System.IO;
using NeonRoyale.AI;
using NeonRoyale.Animation;
using NeonRoyale.Core;
using NeonRoyale.Player;
using NeonRoyale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    internal static class TrainingTraversalIntegrationPlayModeTest
    {
        private const string ScenePath = "Assets/Scenes/NeonDistrict.unity";
        private const string MarkerPath = "Temp/TestTrainingTraversalIntegration.request";
        private const string ResultPath = "Temp/NeonRoyaleTrainingTraversalIntegration.log";
        private const string ActiveKey = "NeonRoyale.TrainingTraversalIntegration.Active";
        private const string EnteredKey = "NeonRoyale.TrainingTraversalIntegration.Entered";
        private const string PreviousSceneKey = "NeonRoyale.TrainingTraversalIntegration.PreviousScene";
        private const string PreviousModeKey = "NeonRoyale.TrainingTraversalIntegration.PreviousMode";
        private const string StartTimeKey = "NeonRoyale.TrainingTraversalIntegration.StartTime";
        private const double TimeoutSeconds = 30d;

        private enum ProbePhase
        {
            Initialize,
            SettleVault,
            TraverseVault,
            SettleMantle,
            TraverseMantle,
            Recover
        }

        private static ProbePhase phase;
        private static float phaseStartTime;
        private static CharacterController playerController;
        private static CharacterTraversalController playerTraversal;
        private static PandaTraversalContactPolish traversalContact;
        private static TrainingTraversalCourse activeCourse;

        static TrainingTraversalIntegrationPlayModeTest()
        {
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem("Neon Royale/Characters/Unity AI/Test Training Traversal Integration")]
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
            if ((DateTime.UtcNow - started).TotalSeconds >= TimeoutSeconds)
            {
                WriteResult("FAIL: Training integration probe timed out.");
            }

            if (File.Exists(ResultPath))
            {
                EditorApplication.ExitPlaymode();
                return;
            }

            if (Time.timeSinceLevelLoad < 0.8f)
            {
                return;
            }

            if (phase == ProbePhase.Initialize)
            {
                InitializeRuntimeProbe();
            }
            else
            {
                AdvanceTraversalProbe();
            }
        }

        private static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (File.Exists(ResultPath))
            {
                File.Delete(ResultPath);
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.isDirty)
            {
                WriteResult("FAIL: The active scene has unsaved changes, so the integration probe did not replace it.");
                return;
            }

            SessionState.SetString(PreviousSceneKey, activeScene.path);
            SessionState.SetInt(PreviousModeKey, (int)CharacterSelectionState.SelectedMatchMode);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(EnteredKey, false);
            SessionState.SetString(StartTimeKey, DateTime.UtcNow.ToString("O"));
            ResetProbeState();
            CharacterSelectionState.SelectedMatchMode = MatchMode.Training;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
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
                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode
                || !SessionState.GetBool(EnteredKey, false))
            {
                return;
            }

            string result = File.Exists(ResultPath)
                ? File.ReadAllText(ResultPath).Trim()
                : "FAIL: Training integration probe exited without a result.";
            CharacterSelectionState.SelectedMatchMode =
                (MatchMode)SessionState.GetInt(PreviousModeKey, (int)MatchMode.MiniRoyaleWithBots);
            string previousScene = SessionState.GetString(PreviousSceneKey, string.Empty);
            SessionState.EraseBool(ActiveKey);
            SessionState.EraseBool(EnteredKey);
            SessionState.EraseString(PreviousSceneKey);
            SessionState.EraseInt(PreviousModeKey);
            SessionState.EraseString(StartTimeKey);
            ResetProbeState();

            if (!string.IsNullOrEmpty(previousScene) && File.Exists(previousScene))
            {
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
            }

            if (result.StartsWith("PASS", StringComparison.Ordinal))
            {
                Debug.Log("Training traversal integration test passed. " + result);
            }
            else
            {
                Debug.LogError("Training traversal integration test failed. " + result);
            }
        }

        private static void InitializeRuntimeProbe()
        {
            LocalPlayerMarker[] players = UnityEngine.Object.FindObjectsByType<LocalPlayerMarker>();
            TrainingTraversalCourse course = UnityEngine.Object.FindAnyObjectByType<TrainingTraversalCourse>();
            SimpleBattleBot[] bots = UnityEngine.Object.FindObjectsByType<SimpleBattleBot>();
            if (players.Length != 1)
            {
                WriteResult($"FAIL: Training spawned {players.Length} local players; expected 1.");
                return;
            }

            if (course == null)
            {
                WriteResult("FAIL: Training did not create the traversal course.");
                return;
            }

            if (bots.Length != 0)
            {
                WriteResult($"FAIL: Training spawned {bots.Length} bots; expected 0.");
                return;
            }

            GameObject player = players[0].gameObject;
            float spawnError = Vector3.ProjectOnPlane(
                player.transform.position - TrainingTraversalCourse.SpawnPosition,
                Vector3.up).magnitude;
            if (spawnError > 0.15f)
            {
                WriteResult($"FAIL: Training player spawn error is {Format(spawnError)} m.");
                return;
            }

            if (player.GetComponent<CharacterTraversalController>() == null)
            {
                WriteResult("FAIL: The training player has no CharacterTraversalController.");
                return;
            }

            PandaUnityAIPlayableVisual playableVisual = player.GetComponent<PandaUnityAIPlayableVisual>();
            Animator activeAnimator = playableVisual != null && playableVisual.ActiveAnimatedInstance != null
                ? playableVisual.ActiveAnimatedInstance.GetComponentInChildren<Animator>(true)
                : null;
            traversalContact = activeAnimator != null
                ? activeAnimator.GetComponent<PandaTraversalContactPolish>()
                : null;
            if (traversalContact == null || !traversalContact.IsRigReady)
            {
                WriteResult("FAIL: The training Panda has no ready obstacle-adaptive traversal contact rig.");
                return;
            }

            string[] obstacleNames =
            {
                "Step Over Obstacle",
                "Vault Obstacle",
                "Mantle Obstacle"
            };
            for (int i = 0; i < obstacleNames.Length; i++)
            {
                Transform obstacle = course.transform.Find(obstacleNames[i]);
                if (obstacle == null || obstacle.GetComponent<Collider>() == null)
                {
                    WriteResult($"FAIL: Training obstacle '{obstacleNames[i]}' has no collider.");
                    return;
                }
            }

            playerController = player.GetComponent<CharacterController>();
            playerTraversal = player.GetComponent<CharacterTraversalController>();
            activeCourse = course;
            ThirdPersonMotor motor = player.GetComponent<ThirdPersonMotor>();
            if (motor != null)
            {
                motor.enabled = false;
            }

            if (playerController == null)
            {
                WriteResult("FAIL: The training Panda has no CharacterController.");
                return;
            }

            PrepareScenario(new Vector3(0f, 0.025f, -1.65f), ProbePhase.SettleVault);
        }

        private static void AdvanceTraversalProbe()
        {
            if (playerController == null
                || playerTraversal == null
                || traversalContact == null
                || activeCourse == null)
            {
                WriteResult("FAIL: The training traversal contact probe lost a runtime dependency.");
                return;
            }

            float phaseAge = Time.time - phaseStartTime;
            switch (phase)
            {
                case ProbePhase.SettleVault:
                    SettleAndStart(
                        phaseAge,
                        CharacterTraversalKind.Vault,
                        6.2f,
                        false,
                        ProbePhase.TraverseVault);
                    break;

                case ProbePhase.TraverseVault:
                    if (!playerTraversal.IsTraversing)
                    {
                        if (!traversalContact.HasObservedVaultHandContact)
                        {
                            WriteResult("FAIL: The Panda vault never established a readable surface-hand contact.");
                            return;
                        }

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
                    if (!playerTraversal.IsTraversing)
                    {
                        if (!traversalContact.HasObservedMantleHandContact
                            || !traversalContact.HasObservedMantleFootSupport)
                        {
                            WriteResult(
                                "FAIL: The Panda mantle did not establish both hand contact and lead-foot support. " +
                                $"hands={traversalContact.HasObservedMantleHandContact}, " +
                                $"foot={traversalContact.HasObservedMantleFootSupport}.");
                            return;
                        }

                        phase = ProbePhase.Recover;
                        phaseStartTime = Time.time;
                    }
                    break;

                case ProbePhase.Recover:
                    if (phaseAge < 0.35f)
                    {
                        return;
                    }

                    bool ready = traversalContact.HasObservedAdaptiveBodyLean
                        && traversalContact.HasObservedLandingRecovery
                        && traversalContact.PeakHandContactWeight >= 0.42f
                        && traversalContact.PeakFootSupportWeight >= 0.36f
                        && traversalContact.PeakAdaptiveLeanDegrees >= 0.75f;
                    string metrics =
                        $"hand={Format(traversalContact.PeakHandContactWeight)}, " +
                        $"foot={Format(traversalContact.PeakFootSupportWeight)}, " +
                        $"lean={Format(traversalContact.PeakAdaptiveLeanDegrees)}deg, " +
                        $"recovery={traversalContact.HasObservedLandingRecovery}";
                    WriteResult(ready
                        ? "PASS: traversalContact=ready, " + metrics + "."
                        : "FAIL: Traversal contact metrics are incomplete. " + metrics + ".");
                    break;
            }
        }

        private static void PrepareScenario(Vector3 localPosition, ProbePhase settlePhase)
        {
            playerTraversal.CancelTraversal();
            playerController.enabled = false;
            playerController.transform.SetPositionAndRotation(
                activeCourse.transform.position + localPosition,
                Quaternion.LookRotation(Vector3.forward, Vector3.up));
            playerController.enabled = true;
            Physics.SyncTransforms();
            phase = settlePhase;
            phaseStartTime = Time.time;
        }

        private static void SettleAndStart(
            float phaseAge,
            CharacterTraversalKind expectedKind,
            float approachSpeed,
            bool explicitRequest,
            ProbePhase activePhase)
        {
            playerController.Move(Vector3.down * 0.025f);
            if (phaseAge < 0.3f || !playerController.isGrounded)
            {
                return;
            }

            if (!playerTraversal.TryStart(Vector3.forward, approachSpeed, explicitRequest))
            {
                WriteResult(
                    $"FAIL: Runtime Panda could not start {expectedKind}: " +
                    playerTraversal.LastFailureReason);
                return;
            }

            if (playerTraversal.ActiveKind != expectedKind)
            {
                WriteResult(
                    $"FAIL: Runtime Panda classified {playerTraversal.ActiveKind}; expected {expectedKind}.");
                return;
            }

            if (playerTraversal.ObstacleTopPoint == Vector3.zero
                || playerTraversal.ObstacleFrontPoint == Vector3.zero
                || playerTraversal.LandingSurfacePoint == Vector3.zero)
            {
                WriteResult($"FAIL: {expectedKind} did not retain its detected obstacle geometry.");
                return;
            }

            phase = activePhase;
            phaseStartTime = Time.time;
        }

        private static void ResetProbeState()
        {
            phase = ProbePhase.Initialize;
            phaseStartTime = 0f;
            playerController = null;
            playerTraversal = null;
            traversalContact = null;
            activeCourse = null;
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
            if (!File.Exists(ResultPath))
            {
                File.WriteAllText(ResultPath, result + Environment.NewLine);
            }
        }
    }
}
