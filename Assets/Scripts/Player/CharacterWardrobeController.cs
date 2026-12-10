using System.Collections.Generic;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Player
{
    [DefaultExecutionOrder(-900)]
    [DisallowMultipleComponent]
    public sealed class CharacterWardrobeController : MonoBehaviour
    {
        private const string DefaultVisualRootName = "Final Panda 3D Visual";
        private const string WardrobeRootName = "Wardrobe Slots";

        [SerializeField] private CharacterId characterId = CharacterId.Panda;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private string visualRootName = DefaultVisualRootName;
        [SerializeField] private WardrobePresetDefinition defaultPreset;
        [SerializeField] private bool applyDefaultOnAwake;
        [SerializeField] private WardrobeRendererHideRule[] baseHiddenRendererRules;

        private readonly Dictionary<WardrobeSlot, GameObject> equippedPieces = new Dictionary<WardrobeSlot, GameObject>();
        private readonly Dictionary<WardrobeSlot, WardrobePieceDefinition> equippedDefinitions = new Dictionary<WardrobeSlot, WardrobePieceDefinition>();
        private readonly Dictionary<WardrobeSlot, List<Renderer>> hiddenRenderersBySlot = new Dictionary<WardrobeSlot, List<Renderer>>();
        private readonly HashSet<Renderer> baseHiddenRenderers = new HashSet<Renderer>();
        private readonly Dictionary<string, Transform> boneLookup = new Dictionary<string, Transform>();
        private Transform wardrobeRoot;
        private WardrobeSkinSource skinSource;

        public CharacterId CharacterId => characterId;
        public Transform VisualRoot => visualRoot;
        public WardrobePresetDefinition DefaultPreset => defaultPreset;
        public int EquippedPieceCount => equippedPieces.Count;

        private void Awake()
        {
            ResolveVisualRoot();
            EnsureWardrobeRoot();
            RebuildBoneLookup();

            if (applyDefaultOnAwake && defaultPreset != null)
            {
                ApplyPreset(defaultPreset);
            }
        }

        public void Configure(CharacterId id, WardrobePresetDefinition preset, bool applyOnAwake = false)
        {
            characterId = id;
            defaultPreset = preset;
            applyDefaultOnAwake = applyOnAwake;
        }

        public bool TryGetEquippedPiece(WardrobeSlot slot, out WardrobePieceDefinition piece)
        {
            return equippedDefinitions.TryGetValue(slot, out piece);
        }

        public void SetVisualRoot(Transform root)
        {
            visualRoot = root;
            wardrobeRoot = null;
            boneLookup.Clear();
            EnsureWardrobeRoot();
            RebuildBoneLookup();
            ReapplyEquippedRendererHides();
        }

        public void ConfigureBaseHiddenRendererRules(WardrobeRendererHideRule[] rules)
        {
            baseHiddenRendererRules = rules;
            baseHiddenRenderers.Clear();
            ReapplyEquippedRendererHides();
        }

        public WardrobeRendererHideRule[] CreateBaseHiddenRendererRulesCopy()
        {
            if (baseHiddenRendererRules == null)
            {
                return null;
            }

            WardrobeRendererHideRule[] copy = new WardrobeRendererHideRule[baseHiddenRendererRules.Length];
            for (int i = 0; i < baseHiddenRendererRules.Length; i++)
            {
                copy[i] = baseHiddenRendererRules[i];
            }

            return copy;
        }

        public void ApplyPreset(WardrobePresetDefinition preset)
        {
            if (preset == null || preset.Pieces == null)
            {
                return;
            }

            if (preset.CharacterFit != characterId)
            {
                Debug.LogWarning($"{name} tried to apply wardrobe preset {preset.DisplayName} for {preset.CharacterFit}, but this character is {characterId}.");
                return;
            }

            ClearAll();
            foreach (WardrobePieceDefinition piece in preset.Pieces)
            {
                Equip(piece);
            }
        }

        public bool Equip(WardrobePieceDefinition piece)
        {
            if (piece == null)
            {
                return false;
            }

            if (piece.CharacterFit != characterId)
            {
                Debug.LogWarning($"{name} tried to equip wardrobe piece {piece.DisplayName} for {piece.CharacterFit}, but this character is {characterId}.");
                return false;
            }

            GameObject prefab = piece.LoadPrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"{name} cannot equip wardrobe piece {piece.DisplayName} because it has no prefab.");
                return false;
            }

            ResolveVisualRoot();
            EnsureWardrobeRoot();
            RebuildBoneLookup();
            ClearSlot(piece.Slot);
            ApplyRendererHides(piece);

            Transform slotRoot = EnsureSlotRoot(piece.Slot);
            GameObject instance = Instantiate(prefab, slotRoot);
            instance.name = piece.PieceId;
            SetHierarchyActive(instance, true);
            Vector3 prefabLocalPosition = instance.transform.localPosition;
            Quaternion prefabLocalRotation = instance.transform.localRotation;
            Vector3 prefabLocalScale = instance.transform.localScale;
            instance.transform.localPosition = prefabLocalPosition + piece.LocalPositionOffset;
            instance.transform.localRotation = prefabLocalRotation * Quaternion.Euler(piece.LocalEulerOffset);
            instance.transform.localScale = Vector3.Scale(prefabLocalScale, piece.LocalScale);

            SetRenderersEnabled(instance, true);
            SkinStaticMeshes(instance);
            RemapSkinnedMeshes(instance);
            equippedPieces[piece.Slot] = instance;
            equippedDefinitions[piece.Slot] = piece;
            return true;
        }

        public void ClearSlot(WardrobeSlot slot)
        {
            RestoreHiddenRenderers(slot);

            if (equippedPieces.TryGetValue(slot, out GameObject instance) && instance != null)
            {
                Destroy(instance);
            }

            equippedPieces.Remove(slot);
            equippedDefinitions.Remove(slot);
        }

        private void ReapplyEquippedRendererHides()
        {
            List<WardrobePieceDefinition> pieces = new List<WardrobePieceDefinition>(equippedDefinitions.Values);
            foreach (WardrobePieceDefinition piece in pieces)
            {
                if (piece != null)
                {
                    ApplyRendererHides(piece);
                }
            }
        }

        public void ClearAll()
        {
            WardrobeSlot[] slots = (WardrobeSlot[])System.Enum.GetValues(typeof(WardrobeSlot));
            foreach (WardrobeSlot slot in slots)
            {
                ClearSlot(slot);
            }
        }

        private void ResolveVisualRoot()
        {
            if (visualRoot != null)
            {
                return;
            }

            Transform preferred = transform.Find(visualRootName);
            if (preferred != null)
            {
                visualRoot = preferred;
            }
        }

        private void EnsureWardrobeRoot()
        {
            if (visualRoot == null)
            {
                return;
            }

            if (wardrobeRoot != null)
            {
                return;
            }

            Transform existing = visualRoot.Find(WardrobeRootName);
            if (existing != null)
            {
                wardrobeRoot = existing;
                return;
            }

            GameObject root = new GameObject(WardrobeRootName);
            root.transform.SetParent(visualRoot);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            wardrobeRoot = root.transform;
        }

        private Transform EnsureSlotRoot(WardrobeSlot slot)
        {
            EnsureWardrobeRoot();
            string slotName = "Slot_" + slot;
            Transform existing = wardrobeRoot.Find(slotName);
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject(slotName);
            root.transform.SetParent(wardrobeRoot);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            return root.transform;
        }

        private void RebuildBoneLookup()
        {
            boneLookup.Clear();
            skinSource = null;
            if (visualRoot == null)
            {
                return;
            }

            Transform skeletonRoot = ResolveActiveSkeletonRoot();
            Transform[] bones = skeletonRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < bones.Length; i++)
            {
                Transform bone = bones[i];
                if (bone != null && !boneLookup.ContainsKey(bone.name))
                {
                    boneLookup.Add(bone.name, bone);
                }
            }
        }

        private static void SetRenderersEnabled(GameObject instance, bool enabled)
        {
            if (instance == null)
            {
                return;
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null)
                {
                    if (enabled && !renderer.gameObject.activeSelf)
                    {
                        renderer.gameObject.SetActive(true);
                    }

                    renderer.enabled = enabled;
                }
            }
        }

        private Transform ResolveActiveSkeletonRoot()
        {
            Animator[] animators = visualRoot.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator candidate = animators[i];
                if (candidate != null
                    && candidate.isActiveAndEnabled
                    && candidate.transform.Find("Root/Hip") != null)
                {
                    return candidate.transform;
                }
            }

            return visualRoot;
        }

        private void SkinStaticMeshes(GameObject instance)
        {
            MeshFilter[] meshFilters = instance.GetComponentsInChildren<MeshFilter>(true);
            if (meshFilters.Length == 0)
            {
                return;
            }

            WardrobeSkinSource source = ResolveSkinSource();
            if (source == null)
            {
                Debug.LogWarning($"{name} cannot skin {instance.name} because the active Panda skeleton has no readable body skin.");
                return;
            }

            RuntimeWardrobeMeshOwner meshOwner = instance.GetComponent<RuntimeWardrobeMeshOwner>();
            if (meshOwner == null)
            {
                meshOwner = instance.AddComponent<RuntimeWardrobeMeshOwner>();
            }

            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter filter = meshFilters[i];
                MeshRenderer renderer = filter != null ? filter.GetComponent<MeshRenderer>() : null;
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                if (renderer == null || mesh == null || !mesh.isReadable)
                {
                    continue;
                }

                Vector3[] vertices = mesh.vertices;
                BoneWeight[] weights = new BoneWeight[vertices.Length];
                bool hasWeights = true;
                for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                {
                    Vector3 point = visualRoot.InverseTransformPoint(filter.transform.TransformPoint(vertices[vertexIndex]));
                    if (!source.TryFindNearestWeight(point, out weights[vertexIndex]))
                    {
                        hasWeights = false;
                        break;
                    }
                }

                if (!hasWeights)
                {
                    continue;
                }

                Material[] sharedMaterials = renderer.sharedMaterials;
                UnityEngine.Rendering.ShadowCastingMode shadowCastingMode = renderer.shadowCastingMode;
                bool receiveShadows = renderer.receiveShadows;
                UnityEngine.Rendering.LightProbeUsage lightProbeUsage = renderer.lightProbeUsage;
                UnityEngine.Rendering.ReflectionProbeUsage reflectionProbeUsage = renderer.reflectionProbeUsage;
                MotionVectorGenerationMode motionVectorMode = renderer.motionVectorGenerationMode;
                uint renderingLayerMask = renderer.renderingLayerMask;

                Mesh skinnedMesh = Instantiate(mesh);
                skinnedMesh.name = mesh.name + "_RuntimeSkinned";
                Matrix4x4[] bindPoses = new Matrix4x4[source.Bones.Length];
                for (int boneIndex = 0; boneIndex < source.Bones.Length; boneIndex++)
                {
                    bindPoses[boneIndex] = source.Bones[boneIndex].worldToLocalMatrix * filter.transform.localToWorldMatrix;
                }

                skinnedMesh.bindposes = bindPoses;
                skinnedMesh.boneWeights = weights;

                // Adding a SkinnedMeshRenderer removes the incompatible MeshRenderer immediately,
                // so all renderer state must be captured before this call.
                SkinnedMeshRenderer skinnedRenderer = filter.gameObject.AddComponent<SkinnedMeshRenderer>();
                skinnedRenderer.bones = source.Bones;
                skinnedRenderer.rootBone = source.RootBone;
                skinnedRenderer.localBounds = ExpandBounds(mesh.bounds, 1.4f);
                skinnedRenderer.updateWhenOffscreen = true;
                skinnedRenderer.shadowCastingMode = shadowCastingMode;
                skinnedRenderer.receiveShadows = receiveShadows;
                skinnedRenderer.lightProbeUsage = lightProbeUsage;
                skinnedRenderer.reflectionProbeUsage = reflectionProbeUsage;
                skinnedRenderer.motionVectorGenerationMode = motionVectorMode;
                skinnedRenderer.renderingLayerMask = renderingLayerMask;
                skinnedRenderer.sharedMaterials = sharedMaterials;
                skinnedRenderer.sharedMesh = skinnedMesh;

                meshOwner.Track(skinnedMesh);
                Destroy(filter);
            }
        }

        private WardrobeSkinSource ResolveSkinSource()
        {
            if (skinSource != null)
            {
                return skinSource;
            }

            Transform skeletonRoot = ResolveActiveSkeletonRoot();
            SkinnedMeshRenderer[] renderers = skeletonRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            SkinnedMeshRenderer bodyRenderer = null;
            int largestVertexCount = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer candidate = renderers[i];
                Mesh mesh = candidate != null ? candidate.sharedMesh : null;
                if (candidate == null
                    || mesh == null
                    || !mesh.isReadable
                    || candidate.bones == null
                    || candidate.bones.Length == 0
                    || mesh.vertexCount <= largestVertexCount)
                {
                    continue;
                }

                bodyRenderer = candidate;
                largestVertexCount = mesh.vertexCount;
            }

            if (bodyRenderer == null)
            {
                return null;
            }

            skinSource = WardrobeSkinSource.Create(bodyRenderer, visualRoot);
            return skinSource;
        }

        private static Bounds ExpandBounds(Bounds bounds, float scale)
        {
            bounds.extents *= scale;
            return bounds;
        }

        private static void SetHierarchyActive(GameObject instance, bool active)
        {
            if (instance == null)
            {
                return;
            }

            Transform[] transforms = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform child = transforms[i];
                if (child != null)
                {
                    child.gameObject.SetActive(active);
                }
            }
        }

        private void RemapSkinnedMeshes(GameObject instance)
        {
            SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer renderer = renderers[i];
                Transform[] originalBones = renderer.bones;
                if (originalBones == null || originalBones.Length == 0)
                {
                    continue;
                }

                Transform[] remappedBones = new Transform[originalBones.Length];
                bool hasAnyRemap = false;
                for (int boneIndex = 0; boneIndex < originalBones.Length; boneIndex++)
                {
                    Transform original = originalBones[boneIndex];
                    if (original != null && boneLookup.TryGetValue(original.name, out Transform replacement))
                    {
                        remappedBones[boneIndex] = replacement;
                        hasAnyRemap = true;
                    }
                    else
                    {
                        remappedBones[boneIndex] = original;
                    }
                }

                if (hasAnyRemap)
                {
                    renderer.bones = remappedBones;
                    if (renderer.rootBone != null && boneLookup.TryGetValue(renderer.rootBone.name, out Transform rootBone))
                    {
                        renderer.rootBone = rootBone;
                    }
                }
            }
        }

        private void ApplyBaseHiddenRendererRules()
        {
            if (baseHiddenRendererRules == null)
            {
                return;
            }

            for (int i = 0; i < baseHiddenRendererRules.Length; i++)
            {
                ApplyBaseHiddenRendererRule(baseHiddenRendererRules[i].Slot);
            }
        }

        private void ApplyBaseHiddenRendererRule(WardrobeSlot slot)
        {
            if (visualRoot == null || baseHiddenRendererRules == null)
            {
                return;
            }

            string[] tokens = GetBaseHiddenRendererTokens(slot);
            if (tokens == null || tokens.Length == 0)
            {
                return;
            }

            Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || wardrobeRoot != null && renderer.transform.IsChildOf(wardrobeRoot))
                {
                    continue;
                }

                if (ShouldHideRenderer(renderer, tokens))
                {
                    renderer.enabled = false;
                    baseHiddenRenderers.Add(renderer);
                }
            }
        }

        private string[] GetBaseHiddenRendererTokens(WardrobeSlot slot)
        {
            for (int i = 0; i < baseHiddenRendererRules.Length; i++)
            {
                WardrobeRendererHideRule rule = baseHiddenRendererRules[i];
                if (rule.Slot == slot)
                {
                    return rule.RendererNameContains;
                }
            }

            return null;
        }

        private void ApplyRendererHides(WardrobePieceDefinition piece)
        {
            RestoreHiddenRenderers(piece.Slot);
            if (visualRoot == null || piece.HideRendererNameContains == null)
            {
                return;
            }

            List<Renderer> hidden = new List<Renderer>();
            Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || wardrobeRoot != null && renderer.transform.IsChildOf(wardrobeRoot))
                {
                    continue;
                }

                if (ShouldHideRenderer(renderer, piece.HideRendererNameContains))
                {
                    renderer.enabled = false;
                    hidden.Add(renderer);
                }
            }

            if (hidden.Count > 0)
            {
                hiddenRenderersBySlot[piece.Slot] = hidden;
            }
        }

        private static bool ShouldHideRenderer(Renderer renderer, IReadOnlyList<string> tokens)
        {
            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i];
                if (!string.IsNullOrWhiteSpace(token) && renderer.name.Contains(token))
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class WardrobeSkinSource
        {
            private const float CellSize = 0.08f;
            private const int MaximumSearchRadius = 5;

            private readonly Vector3[] points;
            private readonly BoneWeight[] weights;
            private readonly Dictionary<Vector3Int, List<int>> cells;

            private WardrobeSkinSource(
                Transform[] bones,
                Transform rootBone,
                Vector3[] points,
                BoneWeight[] weights,
                Dictionary<Vector3Int, List<int>> cells)
            {
                Bones = bones;
                RootBone = rootBone;
                this.points = points;
                this.weights = weights;
                this.cells = cells;
            }

            public Transform[] Bones { get; }
            public Transform RootBone { get; }

            public static WardrobeSkinSource Create(SkinnedMeshRenderer renderer, Transform relativeTo)
            {
                Mesh mesh = renderer.sharedMesh;
                Vector3[] vertices = mesh.vertices;
                BoneWeight[] boneWeights = mesh.boneWeights;
                if (boneWeights == null || boneWeights.Length != vertices.Length)
                {
                    return null;
                }

                Vector3[] localPoints = new Vector3[vertices.Length];
                var pointCells = new Dictionary<Vector3Int, List<int>>();
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 point = relativeTo.InverseTransformPoint(renderer.transform.TransformPoint(vertices[i]));
                    localPoints[i] = point;
                    Vector3Int cell = ToCell(point);
                    if (!pointCells.TryGetValue(cell, out List<int> indices))
                    {
                        indices = new List<int>();
                        pointCells.Add(cell, indices);
                    }

                    indices.Add(i);
                }

                return new WardrobeSkinSource(
                    renderer.bones,
                    renderer.rootBone != null ? renderer.rootBone : renderer.bones[0],
                    localPoints,
                    boneWeights,
                    pointCells);
            }

            public bool TryFindNearestWeight(Vector3 point, out BoneWeight weight)
            {
                int bestIndex = -1;
                float bestDistance = float.PositiveInfinity;
                Vector3Int center = ToCell(point);
                for (int radius = 0; radius <= MaximumSearchRadius && bestIndex < 0; radius++)
                {
                    for (int x = -radius; x <= radius; x++)
                    {
                        for (int y = -radius; y <= radius; y++)
                        {
                            for (int z = -radius; z <= radius; z++)
                            {
                                Vector3Int cell = new Vector3Int(center.x + x, center.y + y, center.z + z);
                                if (!cells.TryGetValue(cell, out List<int> indices))
                                {
                                    continue;
                                }

                                for (int i = 0; i < indices.Count; i++)
                                {
                                    int index = indices[i];
                                    float distance = (points[index] - point).sqrMagnitude;
                                    if (distance < bestDistance)
                                    {
                                        bestDistance = distance;
                                        bestIndex = index;
                                    }
                                }
                            }
                        }
                    }
                }

                if (bestIndex < 0)
                {
                    weight = default;
                    return false;
                }

                weight = weights[bestIndex];
                return true;
            }

            private static Vector3Int ToCell(Vector3 point)
            {
                return new Vector3Int(
                    Mathf.FloorToInt(point.x / CellSize),
                    Mathf.FloorToInt(point.y / CellSize),
                    Mathf.FloorToInt(point.z / CellSize));
            }
        }

        private void RestoreHiddenRenderers(WardrobeSlot slot)
        {
            if (!hiddenRenderersBySlot.TryGetValue(slot, out List<Renderer> hidden))
            {
                return;
            }

            for (int i = 0; i < hidden.Count; i++)
            {
                if (hidden[i] != null && !baseHiddenRenderers.Contains(hidden[i]))
                {
                    hidden[i].enabled = true;
                }
            }

            hiddenRenderersBySlot.Remove(slot);
        }
    }

    internal sealed class RuntimeWardrobeMeshOwner : MonoBehaviour
    {
        private readonly List<Mesh> meshes = new List<Mesh>();

        public void Track(Mesh mesh)
        {
            if (mesh != null)
            {
                meshes.Add(mesh);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i] != null)
                {
                    Destroy(meshes[i]);
                }
            }
        }
    }
}
