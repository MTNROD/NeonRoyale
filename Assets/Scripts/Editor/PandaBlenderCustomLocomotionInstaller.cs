using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    internal static class PandaBlenderCustomLocomotionInstaller
    {
        private const string MarkerPath = "Temp/InstallPandaBlenderCustomV1.request";
        private const string LogPath = "Temp/NeonRoyalePandaBlenderCustomV1.log";
        private const string SourceGlbPath =
            "Assets/ArtSource/Characters/Panda/BlenderCustom/NR_Panda_CustomLocomotion_V1.glb";
        private const string OutputRoot =
            "Assets/ArtSource/Characters/Panda/BlenderCustom/Unity";
        private const string ClipRoot = OutputRoot + "/Clips";
        private const string ControllerPath = OutputRoot + "/NR_Panda_BlenderCustom_V1_Locomotion.controller";
        private const string RiggedPrefabPath =
            "Assets/Prefabs/Characters/Validation/NR_Character_Panda_BlenderCustomV1.prefab";
        private const string PandaPrefabPath = "Assets/Prefabs/Characters/Panda.prefab";
        private const string LocomotionStateName = "Directional Locomotion V3";
        private const float HeavyLandingThreshold = 0.58f;

        private static readonly string[] CustomClipNames =
        {
            "NR_Panda_Custom_V1_Idle",
            "NR_Panda_Custom_V1_WalkForward",
            "NR_Panda_Custom_V1_WalkBackward",
            "NR_Panda_Custom_V1_WalkLeft",
            "NR_Panda_Custom_V1_WalkRight",
            "NR_Panda_Custom_V1_RunForward",
            "NR_Panda_Custom_V1_RunBackward",
            "NR_Panda_Custom_V1_RunLeft",
            "NR_Panda_Custom_V1_RunRight",
            "NR_Panda_Custom_V1_CrouchIdle",
            "NR_Panda_Custom_V1_CrouchWalkForward",
            "NR_Panda_Custom_V1_CrouchWalkBackward",
            "NR_Panda_Custom_V1_CrouchWalkLeft",
            "NR_Panda_Custom_V1_CrouchWalkRight",
            "NR_Panda_Custom_V1_CrouchArmedIdle",
            "NR_Panda_Custom_V1_CrouchArmedWalkForward",
            "NR_Panda_Custom_V1_CrouchArmedWalkBackward",
            "NR_Panda_Custom_V1_CrouchArmedWalkLeft",
            "NR_Panda_Custom_V1_CrouchArmedWalkRight",
            "NR_Panda_Custom_V1_CrouchAimIdle",
            "NR_Panda_Custom_V1_CrouchAimWalkForward",
            "NR_Panda_Custom_V1_CrouchAimWalkBackward",
            "NR_Panda_Custom_V1_CrouchAimWalkLeft",
            "NR_Panda_Custom_V1_CrouchAimWalkRight",
            "NR_Panda_Custom_V1_CrouchEnter",
            "NR_Panda_Custom_V1_CrouchExit",
            "NR_Panda_Custom_V1_CrouchArmedEnter",
            "NR_Panda_Custom_V1_CrouchArmedExit",
            "NR_Panda_Custom_V1_CrouchAimEnter",
            "NR_Panda_Custom_V1_CrouchAimExit",
            "NR_Panda_Custom_V1_ArmedIdle",
            "NR_Panda_Custom_V1_ArmedWalkForward",
            "NR_Panda_Custom_V1_ArmedWalkBackward",
            "NR_Panda_Custom_V1_ArmedWalkLeft",
            "NR_Panda_Custom_V1_ArmedWalkRight",
            "NR_Panda_Custom_V1_ArmedRunForward",
            "NR_Panda_Custom_V1_ArmedRunBackward",
            "NR_Panda_Custom_V1_ArmedRunLeft",
            "NR_Panda_Custom_V1_ArmedRunRight",
            "NR_Panda_Custom_V1_AimIdle",
            "NR_Panda_Custom_V1_AimWalkForward",
            "NR_Panda_Custom_V1_AimWalkBackward",
            "NR_Panda_Custom_V1_AimWalkLeft",
            "NR_Panda_Custom_V1_AimWalkRight",
            "NR_Panda_Custom_V1_Jump",
            "NR_Panda_Custom_V1_Fall",
            "NR_Panda_Custom_V1_Land",
            "NR_Panda_Custom_V1_ArmedJump",
            "NR_Panda_Custom_V1_ArmedFall",
            "NR_Panda_Custom_V1_ArmedLand",
            "NR_Panda_Custom_V1_RollRecovery",
            "NR_Panda_Custom_V1_ArmedRollRecovery",
            "NR_Panda_Custom_V1_StepOver",
            "NR_Panda_Custom_V1_ArmedStepOver",
            "NR_Panda_Custom_V1_Vault",
            "NR_Panda_Custom_V1_ArmedVault",
            "NR_Panda_Custom_V1_Mantle",
            "NR_Panda_Custom_V1_ArmedMantle",
            "NR_Panda_Custom_V1_StartForward",
            "NR_Panda_Custom_V1_StartBackward",
            "NR_Panda_Custom_V1_StartLeft",
            "NR_Panda_Custom_V1_StartRight",
            "NR_Panda_Custom_V1_StopForward",
            "NR_Panda_Custom_V1_StopBackward",
            "NR_Panda_Custom_V1_StopLeft",
            "NR_Panda_Custom_V1_StopRight",
            "NR_Panda_Custom_V1_TurnLeft90",
            "NR_Panda_Custom_V1_TurnRight90",
            "NR_Panda_Custom_V1_TurnLeft180",
            "NR_Panda_Custom_V1_TurnRight180",
            "NR_Panda_Custom_V1_ArmedStartForward",
            "NR_Panda_Custom_V1_ArmedStartBackward",
            "NR_Panda_Custom_V1_ArmedStartLeft",
            "NR_Panda_Custom_V1_ArmedStartRight",
            "NR_Panda_Custom_V1_ArmedStopForward",
            "NR_Panda_Custom_V1_ArmedStopBackward",
            "NR_Panda_Custom_V1_ArmedStopLeft",
            "NR_Panda_Custom_V1_ArmedStopRight",
            "NR_Panda_Custom_V1_ArmedTurnLeft90",
            "NR_Panda_Custom_V1_ArmedTurnRight90",
            "NR_Panda_Custom_V1_ArmedTurnLeft180",
            "NR_Panda_Custom_V1_ArmedTurnRight180"
        };

        static PandaBlenderCustomLocomotionInstaller()
        {
            EditorApplication.update -= PollMarker;
            EditorApplication.update += PollMarker;
        }

        [MenuItem("Neon Royale/Characters/Animation/Install Panda Blender Custom Locomotion V1")]
        private static void InstallFromMenu()
        {
            BuildAndInstall();
        }

        private static void PollMarker()
        {
            if (!File.Exists(MarkerPath)
                || EditorApplication.isCompiling
                || EditorApplication.isUpdating
                || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            File.Delete(MarkerPath);
            BuildAndInstall();
        }

        internal static void BuildAndInstall()
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(
                LogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Installing Panda Blender Custom Locomotion V1.{Environment.NewLine}");

            try
            {
                EnsureAssetFolder(OutputRoot);
                EnsureAssetFolder(ClipRoot);
                AssetDatabase.ImportAsset(
                    SourceGlbPath,
                    ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

                GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SourceGlbPath);
                if (sourcePrefab == null)
                    throw new InvalidOperationException($"The animated Panda GLB was not imported: {SourceGlbPath}");

                Dictionary<string, AnimationClip> importedClips = LoadImportedClips();
                AnimationClip referenceClip = importedClips[CustomClipNames[0]];
                string bindingPrefix = ResolveSkeletonBindingPrefix(referenceClip);
                Append($"Imported prefab: {sourcePrefab.name}.");
                Append($"Imported clips: {string.Join(", ", importedClips.Keys.OrderBy(name => name))}.");
                Append($"Animation binding prefix: '{bindingPrefix}'.");

                GameObject riggedPrefab = BuildRiggedPrefab(sourcePrefab, bindingPrefix);
                Dictionary<string, AnimationClip> customClips = CopyCustomClips(importedClips, bindingPrefix);
                RuntimeAnimatorController controller = BuildController(customClips);

                // Persist generated assets before serializing references to them into Panda.prefab.
                // Unity 6 Alpha can otherwise retain the transient pre-import object in Play Mode.
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(RiggedPrefabPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.ImportAsset(ControllerPath, ImportAssetOptions.ForceSynchronousImport);
                riggedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RiggedPrefabPath);
                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
                customClips = CustomClipNames.ToDictionary(
                    clipName => clipName,
                    clipName => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{ClipRoot}/{clipName}.anim"),
                    StringComparer.Ordinal);

                ValidateCandidate(riggedPrefab, controller, customClips);
                InstallInGameplay(riggedPrefab, controller);

                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(PandaPrefabPath, ImportAssetOptions.ForceSynchronousImport);
                AssetDatabase.Refresh();
                Append("RESULT: PASS");
                Append("Installed full Blender-authored directional, crouch, airborne, armed and aiming locomotion.");
                Debug.Log($"Panda Blender Custom Locomotion V1 installed. Log: {LogPath}");
            }
            catch (Exception exception)
            {
                Append("RESULT: FAIL");
                Append(exception.ToString());
                Debug.LogError("Panda Blender Custom Locomotion V1 failed: " + exception.Message);
                Debug.LogException(exception);
            }
        }

        private static Dictionary<string, AnimationClip> LoadImportedClips()
        {
            AnimationClip[] allClips = AssetDatabase.LoadAllAssetsAtPath(SourceGlbPath)
                .OfType<AnimationClip>()
                .Where(clip => clip != null && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                .ToArray();
            var result = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (string expectedName in CustomClipNames)
            {
                AnimationClip clip = allClips.FirstOrDefault(candidate =>
                    string.Equals(candidate.name, expectedName, StringComparison.Ordinal));
                if (clip == null)
                {
                    clip = allClips.FirstOrDefault(candidate =>
                        candidate.name.IndexOf(expectedName, StringComparison.OrdinalIgnoreCase) >= 0);
                }

                if (clip == null)
                {
                    string available = string.Join(", ", allClips.Select(candidate => candidate.name));
                    throw new InvalidOperationException(
                        $"Missing imported clip {expectedName}. Available clips: {available}");
                }

                result.Add(expectedName, clip);
            }

            return result;
        }

        private static string ResolveSkeletonBindingPrefix(AnimationClip clip)
        {
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
            EditorCurveBinding rootBinding = bindings.FirstOrDefault(binding =>
                binding.path.Equals("Root", StringComparison.Ordinal)
                || binding.path.StartsWith("Root/", StringComparison.Ordinal)
                || binding.path.Contains("/Root/", StringComparison.Ordinal));
            if (string.IsNullOrEmpty(rootBinding.path))
                throw new InvalidOperationException($"Clip {clip.name} has no Root skeleton bindings.");

            int rootIndex = rootBinding.path.IndexOf("Root", StringComparison.Ordinal);
            return rootIndex <= 0 ? string.Empty : rootBinding.path.Substring(0, rootIndex);
        }

        private static GameObject BuildRiggedPrefab(GameObject sourcePrefab, string bindingPrefix)
        {
            GameObject instance = UnityEngine.Object.Instantiate(sourcePrefab);
            instance.name = "NR Character Panda Blender Custom V1";
            try
            {
                if (PrefabUtility.IsPartOfPrefabInstance(instance))
                {
                    PrefabUtility.UnpackPrefabInstance(
                        instance,
                        PrefabUnpackMode.Completely,
                        InteractionMode.AutomatedAction);
                }

                Transform skeletonRoot = ResolveSkeletonRoot(instance.transform, bindingPrefix);
                if (skeletonRoot == null || skeletonRoot.Find("Root/Hip") == null)
                    throw new InvalidOperationException("Could not resolve the Blender Panda skeleton root above Root/Hip.");

                foreach (Animator existingAnimator in instance.GetComponentsInChildren<Animator>(true))
                    UnityEngine.Object.DestroyImmediate(existingAnimator);

                Animator animator = skeletonRoot.gameObject.AddComponent<Animator>();
                animator.avatar = null;
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, RiggedPrefabPath);
                if (saved == null)
                    throw new InvalidOperationException($"Could not save {RiggedPrefabPath}.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(RiggedPrefabPath);
        }

        private static Transform ResolveSkeletonRoot(Transform instanceRoot, string bindingPrefix)
        {
            string relativePath = bindingPrefix.TrimEnd('/');
            if (string.IsNullOrEmpty(relativePath))
            {
                if (instanceRoot.Find("Root/Hip") != null)
                    return instanceRoot;
            }
            else
            {
                Transform byPath = instanceRoot.Find(relativePath);
                if (byPath != null && byPath.Find("Root/Hip") != null)
                    return byPath;
            }

            return instanceRoot.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(candidate => candidate.Find("Root/Hip") != null);
        }

        private static Dictionary<string, AnimationClip> CopyCustomClips(
            IReadOnlyDictionary<string, AnimationClip> importedClips,
            string bindingPrefix)
        {
            var result = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (string clipName in CustomClipNames)
            {
                AnimationClip source = importedClips[clipName];
                string destinationPath = $"{ClipRoot}/{clipName}.anim";
                AssetDatabase.DeleteAsset(destinationPath);
                bool loops = !clipName.EndsWith("Jump", StringComparison.Ordinal)
                    && !clipName.EndsWith("Land", StringComparison.Ordinal)
                    && !clipName.EndsWith("RollRecovery", StringComparison.Ordinal)
                    && !clipName.EndsWith("StepOver", StringComparison.Ordinal)
                    && !clipName.EndsWith("Vault", StringComparison.Ordinal)
                    && !clipName.EndsWith("Mantle", StringComparison.Ordinal)
                    && !clipName.EndsWith("Enter", StringComparison.Ordinal)
                    && !clipName.EndsWith("Exit", StringComparison.Ordinal)
                    && clipName.IndexOf("Start", StringComparison.Ordinal) < 0
                    && clipName.IndexOf("Stop", StringComparison.Ordinal) < 0
                    && clipName.IndexOf("Turn", StringComparison.Ordinal) < 0;

                AnimationClip destination = new AnimationClip
                {
                    name = clipName,
                    frameRate = source.frameRate,
                    legacy = false,
                    wrapMode = loops ? WrapMode.Loop : WrapMode.ClampForever
                };
                foreach (EditorCurveBinding sourceBinding in AnimationUtility.GetCurveBindings(source))
                {
                    EditorCurveBinding destinationBinding = sourceBinding;
                    destinationBinding.path = StripBindingPrefix(sourceBinding.path, bindingPrefix);
                    AnimationCurve curve = AnimationUtility.GetEditorCurve(source, sourceBinding);
                    AnimationUtility.SetEditorCurve(destination, destinationBinding, curve);
                }

                foreach (EditorCurveBinding sourceBinding in AnimationUtility.GetObjectReferenceCurveBindings(source))
                {
                    EditorCurveBinding destinationBinding = sourceBinding;
                    destinationBinding.path = StripBindingPrefix(sourceBinding.path, bindingPrefix);
                    ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(source, sourceBinding);
                    AnimationUtility.SetObjectReferenceCurve(destination, destinationBinding, keys);
                }

                destination.EnsureQuaternionContinuity();
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(destination);
                settings.loopTime = loops;
                settings.loopBlend = loops;
                settings.loopBlendOrientation = loops;
                settings.keepOriginalOrientation = true;
                settings.keepOriginalPositionY = true;
                settings.keepOriginalPositionXZ = true;
                AnimationUtility.SetAnimationClipSettings(destination, settings);
                AssetDatabase.CreateAsset(destination, destinationPath);
                result.Add(clipName, AssetDatabase.LoadAssetAtPath<AnimationClip>(destinationPath));
            }

            return result;
        }

        private static string StripBindingPrefix(string path, string bindingPrefix)
        {
            if (string.IsNullOrEmpty(bindingPrefix))
                return path;
            if (!path.StartsWith(bindingPrefix, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"Animation path '{path}' does not share expected prefix '{bindingPrefix}'.");
            return path.Substring(bindingPrefix.Length);
        }

        private static RuntimeAnimatorController BuildController(
            IReadOnlyDictionary<string, AnimationClip> customClips)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.parameters = new[]
            {
                FloatParameter("Speed"), FloatParameter("MoveX"), FloatParameter("MoveY"), FloatParameter("TurnRate"),
                FloatParameter("TransitionX"), FloatParameter("TransitionY"), FloatParameter("PivotAmount"),
                FloatParameter("GaitPlaybackRate", 1f), FloatParameter("Acceleration"), FloatParameter("DirectionChange"),
                BoolParameter("Aiming"), BoolParameter("Armed"), BoolParameter("Crouched"),
                BoolParameter("Grounded", true), BoolParameter("RollRecovery"),
                BoolParameter("Traversing"), IntParameter("TraversalKind"),
                FloatParameter("VerticalSpeed"), FloatParameter("VerticalPhase"), FloatParameter("LandingImpact"),
                FloatParameter("LandingDirectionX"), FloatParameter("LandingDirectionY"),
                FloatParameter("LandingPlanarSpeed"),
                TriggerParameter("StartMovement"), TriggerParameter("StopMovement"), TriggerParameter("Pivot")
            };

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in stateMachine.states)
                stateMachine.RemoveState(child.state);

            AnimatorState locomotion = AddState(
                stateMachine,
                LocomotionStateName,
                BuildDirectionalTree(controller, "Unarmed Locomotion", customClips, string.Empty, 0.5f, true));
            AnimatorState armedLocomotion = AddState(
                stateMachine,
                "Armed Locomotion",
                BuildDirectionalTree(controller, "Armed Locomotion", customClips, "Armed", 0.5f, true));
            AnimatorState aimLocomotion = AddState(
                stateMachine,
                "Aim Locomotion",
                BuildDirectionalTree(controller, "Aim Locomotion", customClips, "Aim", 0.36f, false));
            AnimatorState crouchLocomotion = AddState(
                stateMachine,
                "Crouched Locomotion",
                BuildDirectionalTree(controller, "Crouched Locomotion", customClips, "Crouch", 0.28f, false));
            AnimatorState crouchArmedLocomotion = AddState(
                stateMachine,
                "Crouched Armed Locomotion",
                BuildDirectionalTree(controller, "Crouched Armed Locomotion", customClips, "CrouchArmed", 0.28f, false));
            AnimatorState crouchAimLocomotion = AddState(
                stateMachine,
                "Crouched Aim Locomotion",
                BuildDirectionalTree(controller, "Crouched Aim Locomotion", customClips, "CrouchAim", 0.28f, false));
            foreach (AnimatorState gaitState in new[]
                     {
                         locomotion, armedLocomotion, aimLocomotion,
                         crouchLocomotion, crouchArmedLocomotion, crouchAimLocomotion
                     })
            {
                ConfigureGaitPlayback(gaitState);
            }
            AnimatorState crouchEnter = AddState(
                stateMachine, "Enter Crouch", GetCustomClip(customClips, "CrouchEnter"));
            AnimatorState crouchExit = AddState(
                stateMachine, "Exit Crouch", GetCustomClip(customClips, "CrouchExit"));
            AnimatorState crouchArmedEnter = AddState(
                stateMachine, "Armed Enter Crouch", GetCustomClip(customClips, "CrouchArmedEnter"));
            AnimatorState crouchArmedExit = AddState(
                stateMachine, "Armed Exit Crouch", GetCustomClip(customClips, "CrouchArmedExit"));
            AnimatorState crouchAimEnter = AddState(
                stateMachine, "Aim Enter Crouch", GetCustomClip(customClips, "CrouchAimEnter"));
            AnimatorState crouchAimExit = AddState(
                stateMachine, "Aim Exit Crouch", GetCustomClip(customClips, "CrouchAimExit"));
            foreach (AnimatorState crouchState in new[]
                     {
                         crouchLocomotion, crouchArmedLocomotion, crouchAimLocomotion,
                         crouchEnter, crouchExit, crouchArmedEnter, crouchArmedExit,
                         crouchAimEnter, crouchAimExit
                     })
            {
                crouchState.tag = "Crouch";
            }
            AnimatorState startMovement = AddState(
                stateMachine,
                "Start Movement",
                BuildTransitionTree(controller, "Unarmed Start", customClips, "Start"));
            AnimatorState stopMovement = AddState(
                stateMachine,
                "Stop Movement",
                BuildTransitionTree(controller, "Unarmed Stop", customClips, "Stop"));
            AnimatorState pivot = AddState(
                stateMachine,
                "Turn In Place",
                BuildTurnTree(controller, "Unarmed Turn", customClips, string.Empty));
            AnimatorState armedStartMovement = AddState(
                stateMachine,
                "Armed Start Movement",
                BuildTransitionTree(controller, "Armed Start", customClips, "ArmedStart"));
            AnimatorState armedStopMovement = AddState(
                stateMachine,
                "Armed Stop Movement",
                BuildTransitionTree(controller, "Armed Stop", customClips, "ArmedStop"));
            AnimatorState armedPivot = AddState(
                stateMachine,
                "Armed Turn In Place",
                BuildTurnTree(controller, "Armed Turn", customClips, "Armed"));
            ConfigureGaitPlayback(startMovement);
            ConfigureGaitPlayback(armedStartMovement);
            stateMachine.defaultState = locomotion;

            AddEnterCrouchTransitions(
                locomotion, crouchEnter, crouchArmedEnter, crouchAimEnter);
            AddTransition(locomotion, aimLocomotion, 0.1f, false, 0f,
                IfNot("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(locomotion, armedLocomotion, 0.12f, false, 0f,
                IfNot("Crouched"), If("Armed"), IfNot("Aiming"));

            AddEnterCrouchTransitions(
                armedLocomotion, crouchEnter, crouchArmedEnter, crouchAimEnter);
            AddTransition(armedLocomotion, aimLocomotion, 0.1f, false, 0f,
                IfNot("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(armedLocomotion, locomotion, 0.12f, false, 0f,
                IfNot("Crouched"), IfNot("Armed"));

            AddEnterCrouchTransitions(
                aimLocomotion, crouchEnter, crouchArmedEnter, crouchAimEnter);
            AddTransition(aimLocomotion, locomotion, 0.1f, false, 0f,
                IfNot("Crouched"), IfNot("Armed"));
            AddTransition(aimLocomotion, armedLocomotion, 0.1f, false, 0f,
                IfNot("Crouched"), If("Armed"), IfNot("Aiming"));

            AddTransition(crouchLocomotion, crouchAimLocomotion, 0.1f, false, 0f,
                If("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(crouchLocomotion, crouchArmedLocomotion, 0.1f, false, 0f,
                If("Crouched"), If("Armed"), IfNot("Aiming"));
            AddExitCrouchTransitions(
                crouchLocomotion, crouchExit, crouchArmedExit, crouchAimExit);

            AddTransition(crouchArmedLocomotion, crouchAimLocomotion, 0.1f, false, 0f,
                If("Crouched"), If("Aiming"));
            AddTransition(crouchArmedLocomotion, crouchLocomotion, 0.1f, false, 0f,
                If("Crouched"), IfNot("Armed"));
            AddExitCrouchTransitions(
                crouchArmedLocomotion, crouchExit, crouchArmedExit, crouchAimExit);

            AddTransition(crouchAimLocomotion, crouchLocomotion, 0.1f, false, 0f,
                If("Crouched"), IfNot("Armed"));
            AddTransition(crouchAimLocomotion, crouchArmedLocomotion, 0.1f, false, 0f,
                If("Crouched"), If("Armed"), IfNot("Aiming"));
            AddExitCrouchTransitions(
                crouchAimLocomotion, crouchExit, crouchArmedExit, crouchAimExit);

            foreach (AnimatorState enterState in new[] { crouchEnter, crouchArmedEnter, crouchAimEnter })
            {
                AddCrouchEnterCompletionTransitions(
                    enterState,
                    crouchLocomotion,
                    crouchArmedLocomotion,
                    crouchAimLocomotion,
                    crouchExit,
                    crouchArmedExit,
                    crouchAimExit);
            }

            foreach (AnimatorState exitState in new[] { crouchExit, crouchArmedExit, crouchAimExit })
            {
                AddCrouchExitCompletionTransitions(
                    exitState,
                    locomotion,
                    armedLocomotion,
                    aimLocomotion,
                    crouchEnter,
                    crouchArmedEnter,
                    crouchAimEnter);
            }

            AddTransition(locomotion, startMovement, 0.04f, false, 0f,
                If("StartMovement"), IfNot("Armed"), IfNot("Crouched"));
            AddTransition(locomotion, stopMovement, 0.04f, false, 0f,
                If("StopMovement"), IfNot("Armed"), IfNot("Crouched"));
            AddTransition(locomotion, pivot, 0.05f, false, 0f,
                If("Pivot"), IfNot("Armed"), IfNot("Crouched"));
            foreach (AnimatorState armedGroundState in new[] { armedLocomotion, aimLocomotion })
            {
                AddTransition(armedGroundState, armedStartMovement, 0.04f, false, 0f,
                    If("StartMovement"), If("Armed"), IfNot("Crouched"));
                AddTransition(armedGroundState, armedStopMovement, 0.04f, false, 0f,
                    If("StopMovement"), If("Armed"), IfNot("Crouched"));
                AddTransition(armedGroundState, armedPivot, 0.05f, false, 0f,
                    If("Pivot"), If("Armed"), IfNot("Crouched"));
            }

            foreach (AnimatorState transitionState in new[] { startMovement, stopMovement, pivot })
            {
                AddEnterCrouchTransitions(
                    transitionState, crouchEnter, crouchArmedEnter, crouchAimEnter);
                AddTransition(transitionState, aimLocomotion, 0.09f, true, 0.78f,
                    IfNot("Crouched"), If("Armed"), If("Aiming"));
                AddTransition(transitionState, armedLocomotion, 0.09f, true, 0.78f,
                    IfNot("Crouched"), If("Armed"), IfNot("Aiming"));
                AddTransition(transitionState, locomotion, 0.09f, true, 0.78f,
                    IfNot("Crouched"), IfNot("Armed"));
            }

            foreach (AnimatorState transitionState in new[] { armedStartMovement, armedStopMovement, armedPivot })
            {
                AddEnterCrouchTransitions(
                    transitionState, crouchEnter, crouchArmedEnter, crouchAimEnter);
                AddTransition(transitionState, aimLocomotion, 0.09f, true, 0.78f,
                    IfNot("Crouched"), If("Armed"), If("Aiming"));
                AddTransition(transitionState, armedLocomotion, 0.09f, true, 0.78f,
                    IfNot("Crouched"), If("Armed"), IfNot("Aiming"));
                AddTransition(transitionState, locomotion, 0.09f, true, 0.78f,
                    IfNot("Crouched"), IfNot("Armed"));
            }

            AnimatorState jumpState = AddState(
                stateMachine, "Jump Takeoff", GetCustomClip(customClips, "Jump"));
            AnimatorState fallState = AddState(
                stateMachine, "Airborne Fall", GetCustomClip(customClips, "Fall"));
            AnimatorState apexState = AddState(
                stateMachine,
                "Airborne Apex",
                BuildVerticalApexTree(controller, "Airborne Apex", customClips, string.Empty));
            AnimatorState lightLandState = AddState(
                stateMachine, "Light Landing", GetCustomClip(customClips, "Land"));
            AnimatorState heavyLandState = AddState(
                stateMachine, "Heavy Landing", GetCustomClip(customClips, "Land"));
            AnimatorState armedJumpState = AddState(
                stateMachine, "Armed Jump Takeoff", GetCustomClip(customClips, "ArmedJump"));
            AnimatorState armedFallState = AddState(
                stateMachine, "Armed Airborne Fall", GetCustomClip(customClips, "ArmedFall"));
            AnimatorState armedApexState = AddState(
                stateMachine,
                "Armed Airborne Apex",
                BuildVerticalApexTree(controller, "Armed Airborne Apex", customClips, "Armed"));
            AnimatorState armedLightLandState = AddState(
                stateMachine, "Armed Light Landing", GetCustomClip(customClips, "ArmedLand"));
            AnimatorState armedHeavyLandState = AddState(
                stateMachine, "Armed Heavy Landing", GetCustomClip(customClips, "ArmedLand"));
            AnimatorState rollRecoveryState = AddState(
                stateMachine, "Roll Recovery", GetCustomClip(customClips, "RollRecovery"));
            AnimatorState armedRollRecoveryState = AddState(
                stateMachine, "Armed Roll Recovery", GetCustomClip(customClips, "ArmedRollRecovery"));
            AnimatorState stepOverState = AddState(
                stateMachine, "Step Over", GetCustomClip(customClips, "StepOver"));
            AnimatorState armedStepOverState = AddState(
                stateMachine, "Armed Step Over", GetCustomClip(customClips, "ArmedStepOver"));
            AnimatorState vaultState = AddState(
                stateMachine, "Vault", GetCustomClip(customClips, "Vault"));
            AnimatorState armedVaultState = AddState(
                stateMachine, "Armed Vault", GetCustomClip(customClips, "ArmedVault"));
            AnimatorState mantleState = AddState(
                stateMachine, "Mantle", GetCustomClip(customClips, "Mantle"));
            AnimatorState armedMantleState = AddState(
                stateMachine, "Armed Mantle", GetCustomClip(customClips, "ArmedMantle"));
            ConfigureLandingState(lightLandState, 1.08f);
            ConfigureLandingState(heavyLandState, 0.82f);
            ConfigureLandingState(armedLightLandState, 1.08f);
            ConfigureLandingState(armedHeavyLandState, 0.82f);
            ConfigureRollState(rollRecoveryState);
            ConfigureRollState(armedRollRecoveryState);
            foreach (AnimatorState traversalState in new[]
                     {
                         stepOverState, armedStepOverState,
                         vaultState, armedVaultState,
                         mantleState, armedMantleState
                     })
            {
                ConfigureTraversalState(traversalState);
            }
            foreach (AnimatorState groundState in new[]
                     {
                         locomotion, armedLocomotion, aimLocomotion,
                         crouchLocomotion, crouchArmedLocomotion, crouchAimLocomotion,
                         crouchEnter, crouchExit, crouchArmedEnter, crouchArmedExit,
                         crouchAimEnter, crouchAimExit,
                         startMovement, stopMovement, pivot,
                         armedStartMovement, armedStopMovement, armedPivot
                     })
            {
                AddTraversalEntryTransitions(
                    groundState,
                    stepOverState,
                    armedStepOverState,
                    vaultState,
                    armedVaultState,
                    mantleState,
                    armedMantleState);
                AddTransition(groundState, armedJumpState, 0.07f, false, 0f,
                    If("Armed"), IfNot("Grounded"), Greater("VerticalSpeed", 0.05f));
                AddTransition(groundState, jumpState, 0.07f, false, 0f,
                    IfNot("Armed"), IfNot("Grounded"), Greater("VerticalSpeed", 0.05f));
                AddTransition(groundState, armedFallState, 0.08f, false, 0f,
                    If("Armed"), IfNot("Grounded"), Less("VerticalSpeed", -0.05f));
                AddTransition(groundState, fallState, 0.08f, false, 0f,
                    IfNot("Armed"), IfNot("Grounded"), Less("VerticalSpeed", -0.05f));
            }

            foreach ((AnimatorState unarmed, AnimatorState armed) in new[]
                     {
                         (stepOverState, armedStepOverState),
                         (vaultState, armedVaultState),
                         (mantleState, armedMantleState)
                     })
            {
                AddTransition(unarmed, armed, 0.06f, false, 0f,
                    If("Traversing"), If("Armed"));
                AddTransition(armed, unarmed, 0.06f, false, 0f,
                    If("Traversing"), IfNot("Armed"));
            }

            foreach (AnimatorState traversalState in new[]
                     {
                         stepOverState, armedStepOverState,
                         vaultState, armedVaultState,
                         mantleState, armedMantleState
                     })
            {
                AddTransition(traversalState, armedFallState, 0.06f, false, 0f,
                    IfNot("Traversing"), IfNot("Grounded"), If("Armed"));
                AddTransition(traversalState, fallState, 0.06f, false, 0f,
                    IfNot("Traversing"), IfNot("Grounded"), IfNot("Armed"));
                AddTraversalExitTransitions(
                    traversalState,
                    locomotion,
                    armedLocomotion,
                    aimLocomotion,
                    crouchLocomotion,
                    crouchArmedLocomotion,
                    crouchAimLocomotion);
            }

            AddTransition(jumpState, apexState, 0.1f, false, 0f,
                IfNot("Armed"), Less("VerticalPhase", 0.32f));
            AddTransition(jumpState, armedJumpState, 0.08f, false, 0f,
                If("Armed"));
            AddLandingTransitions(
                jumpState, lightLandState, heavyLandState, rollRecoveryState, false);
            AddTransition(apexState, fallState, 0.1f, false, 0f,
                IfNot("Armed"), Less("VerticalPhase", -0.18f));
            AddTransition(apexState, jumpState, 0.08f, false, 0f,
                IfNot("Armed"), Greater("VerticalPhase", 0.42f));
            AddTransition(apexState, armedApexState, 0.08f, false, 0f,
                If("Armed"));
            AddLandingTransitions(
                apexState, lightLandState, heavyLandState, rollRecoveryState, false);
            AddTransition(fallState, armedFallState, 0.08f, false, 0f,
                If("Armed"));
            AddLandingTransitions(
                fallState, lightLandState, heavyLandState, rollRecoveryState, false);

            AddTransition(armedJumpState, armedApexState, 0.1f, false, 0f,
                If("Armed"), Less("VerticalPhase", 0.32f));
            AddTransition(armedJumpState, jumpState, 0.08f, false, 0f,
                IfNot("Armed"));
            AddLandingTransitions(
                armedJumpState,
                armedLightLandState,
                armedHeavyLandState,
                armedRollRecoveryState,
                true);
            AddTransition(armedApexState, armedFallState, 0.1f, false, 0f,
                If("Armed"), Less("VerticalPhase", -0.18f));
            AddTransition(armedApexState, armedJumpState, 0.08f, false, 0f,
                If("Armed"), Greater("VerticalPhase", 0.42f));
            AddTransition(armedApexState, apexState, 0.08f, false, 0f,
                IfNot("Armed"));
            AddLandingTransitions(
                armedApexState,
                armedLightLandState,
                armedHeavyLandState,
                armedRollRecoveryState,
                true);
            AddTransition(armedFallState, fallState, 0.08f, false, 0f,
                IfNot("Armed"));
            AddLandingTransitions(
                armedFallState,
                armedLightLandState,
                armedHeavyLandState,
                armedRollRecoveryState,
                true);

            // These fallbacks cover a landing signal that arrives one Animator
            // evaluation after the conventional heavy-contact transition.
            AddTransition(heavyLandState, rollRecoveryState, 0.04f, false, 0f,
                IfNot("Armed"), If("RollRecovery"));
            AddTransition(armedHeavyLandState, armedRollRecoveryState, 0.04f, false, 0f,
                If("Armed"), If("RollRecovery"));
            AddTransition(rollRecoveryState, armedRollRecoveryState, 0.06f, false, 0f,
                If("Armed"), If("RollRecovery"));
            AddTransition(armedRollRecoveryState, rollRecoveryState, 0.06f, false, 0f,
                IfNot("Armed"), If("RollRecovery"));
            AddTransition(rollRecoveryState, fallState, 0.06f, false, 0f,
                IfNot("Grounded"), IfNot("Armed"));
            AddTransition(rollRecoveryState, armedFallState, 0.06f, false, 0f,
                IfNot("Grounded"), If("Armed"));
            AddTransition(armedRollRecoveryState, fallState, 0.06f, false, 0f,
                IfNot("Grounded"), IfNot("Armed"));
            AddTransition(armedRollRecoveryState, armedFallState, 0.06f, false, 0f,
                IfNot("Grounded"), If("Armed"));

            AddLandingExitTransitions(
                lightLandState,
                0.56f,
                locomotion,
                armedLocomotion,
                aimLocomotion,
                crouchLocomotion,
                crouchArmedLocomotion,
                crouchAimLocomotion);
            AddLandingExitTransitions(
                armedLightLandState,
                0.56f,
                locomotion,
                armedLocomotion,
                aimLocomotion,
                crouchLocomotion,
                crouchArmedLocomotion,
                crouchAimLocomotion);
            AddLandingExitTransitions(
                heavyLandState,
                0.74f,
                locomotion,
                armedLocomotion,
                aimLocomotion,
                crouchLocomotion,
                crouchArmedLocomotion,
                crouchAimLocomotion);
            AddLandingExitTransitions(
                armedHeavyLandState,
                0.74f,
                locomotion,
                armedLocomotion,
                aimLocomotion,
                crouchLocomotion,
                crouchArmedLocomotion,
                crouchAimLocomotion);
            AddLandingExitTransitions(
                rollRecoveryState,
                0.9f,
                locomotion,
                armedLocomotion,
                aimLocomotion,
                crouchLocomotion,
                crouchArmedLocomotion,
                crouchAimLocomotion);
            AddLandingExitTransitions(
                armedRollRecoveryState,
                0.9f,
                locomotion,
                armedLocomotion,
                aimLocomotion,
                crouchLocomotion,
                crouchArmedLocomotion,
                crouchAimLocomotion);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddLandingTransitions(
            AnimatorState airborneState,
            AnimatorState lightLandingState,
            AnimatorState heavyLandingState,
            AnimatorState rollRecoveryState,
            bool armed)
        {
            TransitionCondition armedCondition = armed ? If("Armed") : IfNot("Armed");
            AddTransition(airborneState, rollRecoveryState, 0.045f, false, 0f,
                armedCondition, If("Grounded"), If("RollRecovery"));
            AddTransition(airborneState, heavyLandingState, 0.055f, false, 0f,
                armedCondition, If("Grounded"), IfNot("RollRecovery"),
                Greater("LandingImpact", HeavyLandingThreshold - 0.01f));
            AddTransition(airborneState, lightLandingState, 0.055f, false, 0f,
                armedCondition, If("Grounded"), IfNot("RollRecovery"),
                Less("LandingImpact", HeavyLandingThreshold));
        }

        private static void AddLandingExitTransitions(
            AnimatorState landingState,
            float exitTime,
            AnimatorState locomotion,
            AnimatorState armedLocomotion,
            AnimatorState aimLocomotion,
            AnimatorState crouchLocomotion,
            AnimatorState crouchArmedLocomotion,
            AnimatorState crouchAimLocomotion)
        {
            AddTransition(landingState, crouchAimLocomotion, 0.1f, true, exitTime,
                If("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(landingState, crouchArmedLocomotion, 0.1f, true, exitTime,
                If("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(landingState, crouchLocomotion, 0.1f, true, exitTime,
                If("Crouched"), IfNot("Armed"));
            AddTransition(landingState, aimLocomotion, 0.1f, true, exitTime,
                IfNot("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(landingState, armedLocomotion, 0.1f, true, exitTime,
                IfNot("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(landingState, locomotion, 0.1f, true, exitTime,
                IfNot("Crouched"), IfNot("Armed"));
        }

        private static void AddEnterCrouchTransitions(
            AnimatorState from,
            AnimatorState unarmedEnter,
            AnimatorState armedEnter,
            AnimatorState aimEnter)
        {
            AddTransition(from, aimEnter, 0.04f, false, 0f,
                If("Grounded"), If("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(from, armedEnter, 0.04f, false, 0f,
                If("Grounded"), If("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(from, unarmedEnter, 0.04f, false, 0f,
                If("Grounded"), If("Crouched"), IfNot("Armed"));
        }

        private static void AddExitCrouchTransitions(
            AnimatorState from,
            AnimatorState unarmedExit,
            AnimatorState armedExit,
            AnimatorState aimExit)
        {
            AddTransition(from, aimExit, 0.04f, false, 0f,
                If("Grounded"), IfNot("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(from, armedExit, 0.04f, false, 0f,
                If("Grounded"), IfNot("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(from, unarmedExit, 0.04f, false, 0f,
                If("Grounded"), IfNot("Crouched"), IfNot("Armed"));
        }

        private static void AddCrouchEnterCompletionTransitions(
            AnimatorState enterState,
            AnimatorState unarmedCrouch,
            AnimatorState armedCrouch,
            AnimatorState aimCrouch,
            AnimatorState unarmedExit,
            AnimatorState armedExit,
            AnimatorState aimExit)
        {
            AddExitCrouchTransitions(enterState, unarmedExit, armedExit, aimExit);
            AddTransition(enterState, aimCrouch, 0.06f, true, 0.84f,
                If("Grounded"), If("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(enterState, armedCrouch, 0.06f, true, 0.84f,
                If("Grounded"), If("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(enterState, unarmedCrouch, 0.06f, true, 0.84f,
                If("Grounded"), If("Crouched"), IfNot("Armed"));
        }

        private static void AddCrouchExitCompletionTransitions(
            AnimatorState exitState,
            AnimatorState unarmedStanding,
            AnimatorState armedStanding,
            AnimatorState aimStanding,
            AnimatorState unarmedEnter,
            AnimatorState armedEnter,
            AnimatorState aimEnter)
        {
            AddEnterCrouchTransitions(exitState, unarmedEnter, armedEnter, aimEnter);
            AddTransition(exitState, aimStanding, 0.06f, true, 0.84f,
                If("Grounded"), IfNot("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(exitState, armedStanding, 0.06f, true, 0.84f,
                If("Grounded"), IfNot("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(exitState, unarmedStanding, 0.06f, true, 0.84f,
                If("Grounded"), IfNot("Crouched"), IfNot("Armed"));
        }

        private static BlendTree BuildDirectionalTree(
            AnimatorController controller,
            string treeName,
            IReadOnlyDictionary<string, AnimationClip> clips,
            string prefix,
            float walkThreshold,
            bool includeRun)
        {
            BlendTree tree = new BlendTree
            {
                name = "Panda Blender Custom V1 " + treeName,
                blendType = BlendTreeType.FreeformDirectional2D,
                blendParameter = "MoveX",
                blendParameterY = "MoveY",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(GetCustomClip(clips, prefix + "Idle"), Vector2.zero);
            tree.AddChild(GetCustomClip(clips, prefix + "WalkForward"), new Vector2(0f, walkThreshold));
            tree.AddChild(GetCustomClip(clips, prefix + "WalkBackward"), new Vector2(0f, -walkThreshold));
            tree.AddChild(GetCustomClip(clips, prefix + "WalkLeft"), new Vector2(-walkThreshold, 0f));
            tree.AddChild(GetCustomClip(clips, prefix + "WalkRight"), new Vector2(walkThreshold, 0f));
            if (includeRun)
            {
                tree.AddChild(GetCustomClip(clips, prefix + "RunForward"), new Vector2(0f, 1f));
                tree.AddChild(GetCustomClip(clips, prefix + "RunBackward"), new Vector2(0f, -1f));
                tree.AddChild(GetCustomClip(clips, prefix + "RunLeft"), new Vector2(-1f, 0f));
                tree.AddChild(GetCustomClip(clips, prefix + "RunRight"), new Vector2(1f, 0f));
            }

            return tree;
        }

        private static BlendTree BuildTransitionTree(
            AnimatorController controller,
            string treeName,
            IReadOnlyDictionary<string, AnimationClip> clips,
            string prefix)
        {
            BlendTree tree = new BlendTree
            {
                name = "Panda Blender Custom V1 " + treeName,
                blendType = BlendTreeType.FreeformDirectional2D,
                blendParameter = "TransitionX",
                blendParameterY = "TransitionY",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(GetCustomClip(clips, prefix + "Forward"), new Vector2(0f, 1f));
            tree.AddChild(GetCustomClip(clips, prefix + "Backward"), new Vector2(0f, -1f));
            tree.AddChild(GetCustomClip(clips, prefix + "Left"), new Vector2(-1f, 0f));
            tree.AddChild(GetCustomClip(clips, prefix + "Right"), new Vector2(1f, 0f));
            return tree;
        }

        private static BlendTree BuildTurnTree(
            AnimatorController controller,
            string treeName,
            IReadOnlyDictionary<string, AnimationClip> clips,
            string prefix)
        {
            BlendTree tree = new BlendTree
            {
                name = "Panda Blender Custom V1 " + treeName,
                blendType = BlendTreeType.Simple1D,
                blendParameter = "PivotAmount",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(GetCustomClip(clips, prefix + "TurnLeft180"), -1f);
            tree.AddChild(GetCustomClip(clips, prefix + "TurnLeft90"), -0.5f);
            tree.AddChild(GetCustomClip(clips, prefix + "TurnRight90"), 0.5f);
            tree.AddChild(GetCustomClip(clips, prefix + "TurnRight180"), 1f);
            return tree;
        }

        private static BlendTree BuildVerticalApexTree(
            AnimatorController controller,
            string treeName,
            IReadOnlyDictionary<string, AnimationClip> clips,
            string prefix)
        {
            BlendTree tree = new BlendTree
            {
                name = "Panda Blender Custom V1 " + treeName,
                blendType = BlendTreeType.Simple1D,
                blendParameter = "VerticalPhase",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(GetCustomClip(clips, prefix + "Fall"), -1f);
            tree.AddChild(GetCustomClip(clips, prefix + "Jump"), 1f);
            return tree;
        }

        private static AnimationClip GetCustomClip(
            IReadOnlyDictionary<string, AnimationClip> clips,
            string suffix)
        {
            string name = "NR_Panda_Custom_V1_" + suffix;
            if (!clips.TryGetValue(name, out AnimationClip clip) || clip == null)
                throw new InvalidOperationException($"Missing custom Panda clip: {name}");
            return clip;
        }

        private static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, Motion motion)
        {
            AnimatorState state = stateMachine.AddState(name);
            state.motion = motion;
            state.writeDefaultValues = true;
            return state;
        }

        private static void ConfigureGaitPlayback(AnimatorState state)
        {
            state.speed = 1f;
            state.speedParameter = "GaitPlaybackRate";
            state.speedParameterActive = true;
        }

        private static void ConfigureLandingState(AnimatorState state, float playbackSpeed)
        {
            state.speed = Mathf.Max(0.1f, playbackSpeed);
            state.speedParameterActive = false;
            state.tag = "Landing";
        }

        private static void ConfigureRollState(AnimatorState state)
        {
            state.speed = 1f;
            state.speedParameterActive = false;
            state.tag = "RollRecovery";
        }

        private static void ConfigureTraversalState(AnimatorState state)
        {
            state.speed = 1f;
            state.speedParameterActive = false;
            state.tag = "Traversal";
        }

        private static void AddTraversalEntryTransitions(
            AnimatorState from,
            AnimatorState stepOver,
            AnimatorState armedStepOver,
            AnimatorState vault,
            AnimatorState armedVault,
            AnimatorState mantle,
            AnimatorState armedMantle)
        {
            AddTransition(from, armedStepOver, 0.045f, false, 0f,
                If("Traversing"), EqualTo("TraversalKind", (int)CharacterTraversalKind.StepOver), If("Armed"));
            AddTransition(from, stepOver, 0.045f, false, 0f,
                If("Traversing"), EqualTo("TraversalKind", (int)CharacterTraversalKind.StepOver), IfNot("Armed"));
            AddTransition(from, armedVault, 0.045f, false, 0f,
                If("Traversing"), EqualTo("TraversalKind", (int)CharacterTraversalKind.Vault), If("Armed"));
            AddTransition(from, vault, 0.045f, false, 0f,
                If("Traversing"), EqualTo("TraversalKind", (int)CharacterTraversalKind.Vault), IfNot("Armed"));
            AddTransition(from, armedMantle, 0.045f, false, 0f,
                If("Traversing"), EqualTo("TraversalKind", (int)CharacterTraversalKind.Mantle), If("Armed"));
            AddTransition(from, mantle, 0.045f, false, 0f,
                If("Traversing"), EqualTo("TraversalKind", (int)CharacterTraversalKind.Mantle), IfNot("Armed"));
        }

        private static void AddTraversalExitTransitions(
            AnimatorState from,
            AnimatorState locomotion,
            AnimatorState armedLocomotion,
            AnimatorState aimLocomotion,
            AnimatorState crouchLocomotion,
            AnimatorState crouchArmedLocomotion,
            AnimatorState crouchAimLocomotion)
        {
            AddTransition(from, crouchAimLocomotion, 0.08f, false, 0f,
                IfNot("Traversing"), If("Grounded"), If("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(from, crouchArmedLocomotion, 0.08f, false, 0f,
                IfNot("Traversing"), If("Grounded"), If("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(from, crouchLocomotion, 0.08f, false, 0f,
                IfNot("Traversing"), If("Grounded"), If("Crouched"), IfNot("Armed"));
            AddTransition(from, aimLocomotion, 0.08f, false, 0f,
                IfNot("Traversing"), If("Grounded"), IfNot("Crouched"), If("Armed"), If("Aiming"));
            AddTransition(from, armedLocomotion, 0.08f, false, 0f,
                IfNot("Traversing"), If("Grounded"), IfNot("Crouched"), If("Armed"), IfNot("Aiming"));
            AddTransition(from, locomotion, 0.08f, false, 0f,
                IfNot("Traversing"), If("Grounded"), IfNot("Crouched"), IfNot("Armed"));
        }

        private static AnimatorStateTransition AddTransition(
            AnimatorState from,
            AnimatorState to,
            float duration,
            bool hasExitTime,
            float exitTime,
            params TransitionCondition[] conditions)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = hasExitTime;
            transition.exitTime = exitTime;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.canTransitionToSelf = false;
            foreach (TransitionCondition condition in conditions)
                transition.AddCondition(condition.Mode, condition.Threshold, condition.Parameter);
            return transition;
        }

        private static TransitionCondition If(string parameter)
        {
            return new TransitionCondition(parameter, AnimatorConditionMode.If, 0f);
        }

        private static TransitionCondition IfNot(string parameter)
        {
            return new TransitionCondition(parameter, AnimatorConditionMode.IfNot, 0f);
        }

        private static TransitionCondition Greater(string parameter, float threshold)
        {
            return new TransitionCondition(parameter, AnimatorConditionMode.Greater, threshold);
        }

        private static TransitionCondition Less(string parameter, float threshold)
        {
            return new TransitionCondition(parameter, AnimatorConditionMode.Less, threshold);
        }

        private static TransitionCondition EqualTo(string parameter, int value)
        {
            return new TransitionCondition(parameter, AnimatorConditionMode.Equals, value);
        }

        private static AnimatorControllerParameter FloatParameter(string name, float defaultValue = 0f)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = defaultValue
            };
        }

        private static AnimatorControllerParameter BoolParameter(string name, bool defaultValue = false)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Bool,
                defaultBool = defaultValue
            };
        }

        private static AnimatorControllerParameter IntParameter(string name, int defaultValue = 0)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Int,
                defaultInt = defaultValue
            };
        }

        private static AnimatorControllerParameter TriggerParameter(string name)
        {
            return new AnimatorControllerParameter
            {
                name = name,
                type = AnimatorControllerParameterType.Trigger
            };
        }

        private readonly struct TransitionCondition
        {
            public TransitionCondition(string parameter, AnimatorConditionMode mode, float threshold)
            {
                Parameter = parameter;
                Mode = mode;
                Threshold = threshold;
            }

            public string Parameter { get; }
            public AnimatorConditionMode Mode { get; }
            public float Threshold { get; }
        }

        private static void ValidateCandidate(
            GameObject riggedPrefab,
            RuntimeAnimatorController controller,
            IReadOnlyDictionary<string, AnimationClip> clips)
        {
            if (riggedPrefab == null)
                throw new InvalidOperationException("The Blender custom Panda rig prefab is null.");
            if (controller == null)
                throw new InvalidOperationException("The Blender custom Panda controller is null.");

            GameObject instance = UnityEngine.Object.Instantiate(riggedPrefab);
            instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Animator animator = instance.GetComponentsInChildren<Animator>(true)
                    .FirstOrDefault(candidate => candidate.transform.Find("Root/Hip") != null);
                if (animator == null)
                    throw new InvalidOperationException("Candidate prefab has no Animator directly above Root/Hip.");

                string[] requiredBones =
                {
                    "Root/Hip",
                    "Root/Hip/Pelvis/L_Thigh/L_Calf/L_Foot",
                    "Root/Hip/Pelvis/R_Thigh/R_Calf/R_Foot",
                    "Root/Hip/Waist/Spine01/Spine02/L_Clavicle/L_Upperarm/L_Forearm/L_Hand",
                    "Root/Hip/Waist/Spine01/Spine02/R_Clavicle/R_Upperarm/R_Forearm/R_Hand"
                };
                foreach (string bonePath in requiredBones)
                {
                    if (animator.transform.Find(bonePath) == null)
                        throw new InvalidOperationException($"Candidate rig is missing {bonePath}.");
                }

                foreach (AnimationClip clip in clips.Values)
                {
                    EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
                    if (bindings.Length == 0)
                        throw new InvalidOperationException($"Clip {clip.name} has no curves.");
                    if (bindings.Any(binding =>
                            !string.IsNullOrEmpty(binding.path)
                            && !binding.path.Equals("Root", StringComparison.Ordinal)
                            && !binding.path.StartsWith("Root/", StringComparison.Ordinal)))
                    {
                        throw new InvalidOperationException($"Clip {clip.name} has bindings outside Root/.");
                    }

                    Append(
                        $"{clip.name}: length={clip.length:0.000}s, frameRate={clip.frameRate:0.#}, " +
                        $"curves={bindings.Length}, loop={AnimationUtility.GetAnimationClipSettings(clip).loopTime}.");
                }

                animator.avatar = null;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.Rebind();
                animator.SetFloat("MoveX", 0f);
                animator.SetFloat("MoveY", 0.25f);
                animator.Play(Animator.StringToHash("Base Layer." + LocomotionStateName), 0, 0f);
                animator.Update(1f / 60f);

                string[] samplePaths =
                {
                    "Root/Hip/Pelvis/L_Thigh",
                    "Root/Hip/Pelvis/R_Thigh",
                    "Root/Hip/Waist/Spine01/Spine02",
                    "Root/Hip/Waist/Spine01/Spine02/L_Clavicle/L_Upperarm",
                    "Root/Hip/Waist/Spine01/Spine02/R_Clavicle/R_Upperarm"
                };
                Dictionary<string, Quaternion> initialRotations = samplePaths.ToDictionary(
                    path => path,
                    path => animator.transform.Find(path).localRotation,
                    StringComparer.Ordinal);
                animator.Update(0.5f);
                int movingBones = samplePaths.Count(path =>
                    Quaternion.Angle(initialRotations[path], animator.transform.Find(path).localRotation) > 0.03f);
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
                Append(
                    $"Controller probe: state={state.shortNameHash}, normalizedTime={state.normalizedTime:0.000}, " +
                    $"movingBones={movingBones}/{samplePaths.Length}.");
                if (movingBones == 0)
                    throw new InvalidOperationException("The candidate Animator controller advances but does not move sampled bones.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void InstallInGameplay(GameObject riggedPrefab, RuntimeAnimatorController controller)
        {
            GameObject pandaRoot = PrefabUtility.LoadPrefabContents(PandaPrefabPath);
            if (pandaRoot == null)
                throw new InvalidOperationException($"Could not load {PandaPrefabPath}.");

            try
            {
                Transform visualRoot = pandaRoot.transform.Find("Final Panda 3D Visual");
                if (visualRoot == null)
                {
                    visualRoot = new GameObject("Final Panda 3D Visual").transform;
                    visualRoot.SetParent(pandaRoot.transform, false);
                }

                Transform wardrobeSlots = visualRoot.Find("Wardrobe Slots");
                if (wardrobeSlots == null)
                {
                    wardrobeSlots = new GameObject("Wardrobe Slots").transform;
                    wardrobeSlots.SetParent(visualRoot, false);
                }

                for (int childIndex = visualRoot.childCount - 1; childIndex >= 0; childIndex--)
                {
                    Transform child = visualRoot.GetChild(childIndex);
                    if (child != wardrobeSlots)
                    {
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                    }
                }

                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = Vector3.one;
                wardrobeSlots.localPosition = Vector3.zero;
                wardrobeSlots.localRotation = Quaternion.identity;
                wardrobeSlots.localScale = Vector3.one;

                PandaUnityAIPlayableVisual playable = pandaRoot.GetComponent<PandaUnityAIPlayableVisual>();
                if (playable == null)
                    playable = pandaRoot.AddComponent<PandaUnityAIPlayableVisual>();
                playable.Configure(
                    riggedPrefab,
                    controller,
                    1.75f,
                    6f,
                    9f,
                    riggedPrefab,
                    false,
                    0f,
                    false,
                    true,
                    true,
                    true,
                    true,
                    true,
                    true,
                    true);
                EditorUtility.SetDirty(playable);

                CombatantEliminationController elimination = pandaRoot.GetComponent<CombatantEliminationController>();
                if (elimination == null)
                    elimination = pandaRoot.AddComponent<CombatantEliminationController>();
                elimination.Configure(1.45f, true);
                EditorUtility.SetDirty(elimination);

                CombatantDamageFeedback damageFeedback = pandaRoot.GetComponent<CombatantDamageFeedback>();
                if (damageFeedback == null)
                    damageFeedback = pandaRoot.AddComponent<CombatantDamageFeedback>();
                damageFeedback.Configure(true, true);
                EditorUtility.SetDirty(damageFeedback);

                CharacterTraversalController traversal = pandaRoot.GetComponent<CharacterTraversalController>();
                if (traversal == null)
                    traversal = pandaRoot.AddComponent<CharacterTraversalController>();
                EditorUtility.SetDirty(traversal);

                CharacterWardrobeController wardrobe = pandaRoot.GetComponent<CharacterWardrobeController>();
                if (wardrobe != null)
                {
                    wardrobe.Configure(CharacterId.Panda, null, false);
                    wardrobe.ConfigureBaseHiddenRendererRules(Array.Empty<WardrobeRendererHideRule>());
                    wardrobe.SetVisualRoot(visualRoot);
                    EditorUtility.SetDirty(wardrobe);
                }

                PrefabUtility.SaveAsPrefabAsset(pandaRoot, PandaPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(pandaRoot);
            }
        }

        private static void EnsureAssetFolder(string assetPath)
        {
            string[] segments = assetPath.Split('/');
            string current = segments[0];
            for (int index = 1; index < segments.Length; index++)
            {
                string next = current + "/" + segments[index];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, segments[index]);
                current = next;
            }
        }

        private static void Append(string message)
        {
            File.AppendAllText(LogPath, message + Environment.NewLine);
        }
    }
}
