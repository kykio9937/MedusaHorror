using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MedusaHorror.EditorTools
{
    public static class W5AlienExpansionBuilder
    {
        const string ScenePath = "Assets/Scenes/W5_AlienGate.unity";
        const string RootName = "W5_AlienExpansion";

        [MenuItem("Medusa/W5 Build Alien Exploration Demo")]
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName);
            var terrain = Object.FindObjectOfType<Terrain>();

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.035f, 0.055f, 0.08f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0045f;
            RenderSettings.ambientLight = new Color(0.12f, 0.16f, 0.22f);

            var landing = Prefab("Assets/Space/Prefabs/landingPad.prefab", root.transform, new Vector3(500f, 0f, 518f), terrain);
            if (landing != null) landing.name = "W5_LandingPad_Abandoned";
            Prefab("Assets/Space/Prefabs/planetaryBuilding.prefab", root.transform, new Vector3(524f, 0f, 520f), terrain);
            Prefab("Assets/Space/Prefabs/furniture/generator.prefab", root.transform, new Vector3(520f, 0f, 523f), terrain);
            Prefab("Assets/Space/Prefabs/furniture/mainCP.prefab", root.transform, new Vector3(519f, 0f, 526f), terrain);
            Prefab("Assets/Space/Prefabs/furniture/monitor.prefab", root.transform, new Vector3(517f, 0f, 525f), terrain);

            for (int i = 0; i < 5; i++)
            {
                float angle = i * 1.25f;
                var p = new Vector3(512f + Mathf.Cos(angle) * (14f + i * 2f), 0f, 525f + Mathf.Sin(angle) * (12f + i * 2f));
                Prefab("Assets/Space/Prefabs/foliage/xenoTree" + (i % 2 == 0 ? "2" : "3") + ".prefab", root.transform, p, terrain);
            }

            Prefab("Assets/Space/Prefabs/props/monolith.prefab", root.transform, new Vector3(498f, 0f, 540f), terrain);
            Prefab("Assets/Space/Prefabs/props/RockSpike.prefab", root.transform, new Vector3(504f, 0f, 542f), terrain);
            Prefab("Assets/Space/Prefabs/props/rockSmall.prefab", root.transform, new Vector3(507f, 0f, 544f), terrain);
            Prefab("Assets/Space/Prefabs/props/stoneDebris.prefab", root.transform, new Vector3(501f, 0f, 536f), terrain);

            var station = Prefab("Assets/Space/Prefabs/spaceStation.prefab", root.transform, new Vector3(550f, 37f, 560f), null);
            if (station != null) station.name = "W5_OrbitStation_Foreshadow";
            var ship = Prefab("Assets/Space/Prefabs/spaceShipNeedle.prefab", root.transform, new Vector3(535f, 26f, 550f), null);
            if (ship != null) ship.name = "W5_UnknownOrbitalContact";
            Prefab("Assets/Space/Prefabs/outerBodies/asteroidA.prefab", root.transform, new Vector3(475f, 42f, 560f), null);
            Prefab("Assets/Space/Prefabs/outerBodies/asteroidC.prefab", root.transform, new Vector3(575f, 55f, 525f), null);

            var beacon = new GameObject("W5_SignalBeacon");
            beacon.transform.SetParent(root.transform, false);
            beacon.transform.position = Ground(530f, 0f, 537f, terrain);
            beacon.AddComponent<BoxCollider>().size = new Vector3(2.2f, 3.2f, 2.2f);
            beacon.AddComponent<MedusaHorror.Gameplay.W5SignalBeacon>();
            Box(beacon.transform, "BeaconBody", new Vector3(0f, 1.2f, 0f), new Vector3(0.35f, 2.4f, 0.35f), new Color(0.12f, 0.18f, 0.22f), false);
            Box(beacon.transform, "BeaconCore", new Vector3(0f, 2.25f, 0f), new Vector3(0.18f, 0.55f, 0.18f), new Color(0.30f, 0.95f, 1f), true);
            var light = beacon.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.2f, 0.85f, 1f);
            light.intensity = 4f;
            light.range = 12f;

            Label(root.transform, "W5 · 中继站外环", new Vector3(524f, 4.4f, 520f), new Color(0.45f, 0.9f, 1f));
            Label(root.transform, "求援信号：三短一长", new Vector3(530f, 3.2f, 537f), new Color(1f, 0.75f, 0.35f));
            Label(root.transform, "轨道目标 · 未登记", new Vector3(550f, 2.5f, 560f), new Color(0.8f, 0.65f, 1f));

            var audio = root.AddComponent<AudioSource>();
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Space/Audio/planetAmbience.wav");
            audio.loop = true;
            audio.spatialBlend = 0f;
            audio.volume = 0.22f;
            audio.playOnAwake = true;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("W5 alien exploration demo built");
        }

        static GameObject Prefab(string path, Transform parent, Vector3 position, Terrain terrain)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { Debug.LogWarning("Missing W5 prefab: " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.position = Ground(position.x, position.y, position.z, terrain);
            return go;
        }

        static Vector3 Ground(float x, float y, float z, Terrain terrain)
        {
            if (terrain != null) y = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
            return new Vector3(x, y, z);
        }

        static void Box(Transform parent, string name, Vector3 localPosition, Vector3 size, Color color, bool emissive)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.SetFloat("_Metallic", 0.4f);
            mat.SetFloat("_Glossiness", 0.5f);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.8f);
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void Label(Transform parent, string text, Vector3 position, Color color)
        {
            var go = new GameObject("W5_Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 44;
            mesh.characterSize = 0.055f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
        }
    }
}
