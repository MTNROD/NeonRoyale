using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.World
{
    [DisallowMultipleComponent]
    public sealed class TrainingTraversalCourse : MonoBehaviour
    {
        private static readonly Vector3 CourseCenter = new Vector3(72f, 0f, 0f);
        private static readonly Vector3 CourseForward = Vector3.forward;

        private Material darkMaterial;
        private Material cyanMaterial;
        private Material magentaMaterial;
        private Material goldMaterial;

        public static Vector3 SpawnPosition => CourseCenter - CourseForward * 9f + Vector3.up * 0.05f;
        public static Quaternion SpawnRotation => Quaternion.LookRotation(CourseForward, Vector3.up);

        public static TrainingTraversalCourse EnsureForCurrentMode()
        {
            if (!CharacterSelectionState.IsTrainingMode)
            {
                return null;
            }

            TrainingTraversalCourse existing = FindAnyObjectByType<TrainingTraversalCourse>();
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject("Training Traversal Course");
            TrainingTraversalCourse course = root.AddComponent<TrainingTraversalCourse>();
            course.Build();
            return course;
        }

        private void Build()
        {
            transform.SetPositionAndRotation(CourseCenter, Quaternion.identity);
            darkMaterial = CreateMaterial(
                "NR Training Course Dark",
                new Color(0.025f, 0.03f, 0.06f),
                new Color(0.01f, 0.02f, 0.05f));
            cyanMaterial = CreateMaterial(
                "NR Training Course Cyan",
                new Color(0.015f, 0.23f, 0.28f),
                new Color(0f, 2.4f, 3.1f));
            magentaMaterial = CreateMaterial(
                "NR Training Course Magenta",
                new Color(0.28f, 0.015f, 0.22f),
                new Color(3f, 0f, 2.2f));
            goldMaterial = CreateMaterial(
                "NR Training Course Gold",
                new Color(0.32f, 0.2f, 0.015f),
                new Color(2.8f, 1.35f, 0.06f));

            CreateBlock(
                "Traversal Runway",
                new Vector3(0f, 0.015f, 0f),
                new Vector3(3.6f, 0.025f, 18f),
                darkMaterial,
                false);

            CreateRunwayEdge(-1.88f, cyanMaterial);
            CreateRunwayEdge(1.88f, magentaMaterial);
            CreateObstacle("Step Over Obstacle", -5.3f, 0.32f, 0.46f, cyanMaterial);
            CreateObstacle("Vault Obstacle", -0.6f, 0.72f, 0.54f, magentaMaterial);
            CreateObstacle("Mantle Obstacle", 4.25f, 1.2f, 1.02f, goldMaterial);
            CreateStartGate();
        }

        private void CreateRunwayEdge(float x, Material material)
        {
            CreateBlock(
                "Traversal Runway Edge",
                new Vector3(x, 0.035f, 0f),
                new Vector3(0.055f, 0.045f, 18f),
                material,
                false);
        }

        private void CreateObstacle(string objectName, float z, float height, float depth, Material accent)
        {
            CreateBlock(
                objectName,
                new Vector3(0f, height * 0.5f, z),
                new Vector3(3.25f, height, depth),
                darkMaterial,
                true);
            CreateBlock(
                objectName + " Neon Top",
                new Vector3(0f, height + 0.018f, z),
                new Vector3(3.32f, 0.035f, depth + 0.07f),
                accent,
                false);

            float markerZ = z - 1.15f;
            CreateBlock(
                objectName + " Approach Marker",
                new Vector3(0f, 0.032f, markerZ),
                new Vector3(1.1f, 0.035f, 0.08f),
                accent,
                false);
        }

        private void CreateStartGate()
        {
            const float gateZ = -7.65f;
            CreateBlock(
                "Traversal Start Pylon Left",
                new Vector3(-1.82f, 0.75f, gateZ),
                new Vector3(0.12f, 1.5f, 0.12f),
                cyanMaterial,
                false);
            CreateBlock(
                "Traversal Start Pylon Right",
                new Vector3(1.82f, 0.75f, gateZ),
                new Vector3(0.12f, 1.5f, 0.12f),
                magentaMaterial,
                false);
        }

        private GameObject CreateBlock(
            string objectName,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool keepCollider)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = objectName;
            block.transform.SetParent(transform, false);
            block.transform.localPosition = localPosition;
            block.transform.localScale = localScale;

            Renderer renderer = block.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!keepCollider)
            {
                Collider collider = block.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }
            }

            return block;
        }

        private static Material CreateMaterial(string materialName, Color baseColor, Color emissionColor)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader)
            {
                name = materialName,
                color = baseColor,
                hideFlags = HideFlags.DontSave
            };

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", baseColor);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emissionColor);
            }

            return material;
        }

        private void OnDestroy()
        {
            DestroyMaterial(darkMaterial);
            DestroyMaterial(cyanMaterial);
            DestroyMaterial(magentaMaterial);
            DestroyMaterial(goldMaterial);
        }

        private static void DestroyMaterial(Material material)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }
    }
}
