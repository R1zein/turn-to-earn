using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Spreads resource nodes over the whole map by biome, slope and distance from the core of
// the base: common ones near, rare ones far. Change the rules and press the button: every
// rule rebuilds its own ResourceArea from scratch, areas placed by hand are not touched.
[CreateAssetMenu(menuName = "Data/Resource Scatter Rules")]
public class ResourceScatterRules : ScriptableObject
{
    [Serializable]
    private class Rule
    {
        [Tooltip("Also the name of its area in the scene")]
        public string Name;
        public GameObject[] Prefabs = new GameObject[0];
        [Tooltip("Grows where one of these layers is the strongest; empty - anywhere")]
        public TerrainLayer[] Biomes = new TerrainLayer[0];
        public int Count = 20;
        [Tooltip("Prefer short trips from the core for the first few nodes of this rule")]
        [Min(0)] public int StarterCount;
        [Tooltip("Metres from the core")]
        public float MinDistance = 30f;
        public float MaxDistance = 2500f;
        public float MinHeight = 42f;
        public float MaxHeight = 650f;
        public float MaxSlope = 25f;
    }

    private const int AttemptsPerPoint = 1200;
    private const float NavMeshTolerance = 1.5f;

    [SerializeField] private int seed = 1;
    [Tooltip("Metres between any two points")]
    [SerializeField] private float spacing = 14f;
    [SerializeField] private float portalClearance = 30f;
    [Tooltip("Nothing but terrain this near, m")]
    [SerializeField] private float obstacleClearance = 2.5f;
    [SerializeField] private Rule[] rules = new Rule[0];

    public string Scatter()
    {
        var anchors = FindFirstObjectByType<LevelAnchors>();
        var core = FindFirstObjectByType<BaseCore>();
        var terrain = FindFirstObjectByType<Terrain>();
        if (anchors == null || core == null || terrain == null)
            return "The open scene needs LevelAnchors, a BaseCore and a Terrain.";

        var taken = new List<Vector3>();
        var areas = new List<ResourceArea>();
        Transform root = RootOf(anchors);
        foreach (ResourceArea area in anchors.ResourceAreas)
        {
            if (area == null || area.transform.parent == root)
                continue;
            areas.Add(area);
            foreach (Transform point in area.transform)
                taken.Add(point.position);
        }
        for (int i = root.childCount - 1; i >= 0; i--)
            DestroyImmediate(root.GetChild(i).gameObject);

        var random = new System.Random(seed);
        var map = new Biomes(terrain);
        string report = "";
        foreach (Rule rule in rules)
        {
            ResourceArea area = CreateArea(rule, root);
            int placed = 0;
            int attempts = rule.Count * AttemptsPerPoint;
            Vector3 centre = core.transform.position;
            while (placed < rule.Count && attempts > 0)
            {
                // Pick the least crowded of several reachable sites. Prefer nearby
                // sites for the first few starter nodes, retaining all safety checks.
                bool starter = placed < rule.StarterCount;
                float best = float.NegativeInfinity;
                Vector3 place = default;
                int candidates = 0;
                int budget = Mathf.Max(1, attempts / (rule.Count - placed));
                while (budget-- > 0 && candidates < (starter ? 8 : 4))
                {
                    attempts--;
                    if (!TryFindPlace(rule, random, centre, terrain, map, anchors, taken, out Vector3 site))
                        continue;

                    candidates++;
                    float score = starter ? -(site - centre).sqrMagnitude : float.PositiveInfinity;
                    if (!starter)
                        foreach (Vector3 other in taken)
                            score = Mathf.Min(score, (other - site).sqrMagnitude);
                    if (score > best)
                    {
                        best = score;
                        place = site;
                    }
                }
                if (candidates == 0)
                    continue;

                var point = new GameObject(rule.Name + " " + placed).transform;
                point.SetParent(area.transform);
                point.SetPositionAndRotation(place, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                taken.Add(place);
                placed++;
            }
            areas.Add(area);
            report += $"{rule.Name}: {placed}/{rule.Count}\n";
        }

        SetAreas(anchors, areas);
        EditorSceneManager.MarkSceneDirty(anchors.gameObject.scene);
        return report;
    }

    // Uniform over the ring between the two distances. Cheap checks first: a route
    // across the island is the slowest of them.
    private bool TryFindPlace(Rule rule, System.Random random, Vector3 centre, Terrain terrain, Biomes map,
        LevelAnchors anchors, List<Vector3> taken, out Vector3 place)
    {
        float inner = rule.MinDistance * rule.MinDistance;
        float outer = rule.MaxDistance * rule.MaxDistance;
        float distance = Mathf.Sqrt(Mathf.Lerp(inner, outer, (float)random.NextDouble()));
        float angle = (float)random.NextDouble() * Mathf.PI * 2f;
        place = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;

        Vector3 local = place - terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        if (local.x < 0f || local.z < 0f || local.x >= size.x || local.z >= size.z)
            return false;

        place.y = terrain.SampleHeight(place) + terrain.transform.position.y;
        if (place.y < rule.MinHeight || place.y > rule.MaxHeight
            || terrain.terrainData.GetSteepness(local.x / size.x, local.z / size.z) > rule.MaxSlope
            || (rule.Biomes.Length > 0 && Array.IndexOf(rule.Biomes, map.At(local.x / size.x, local.z / size.z)) < 0))
            return false;

        foreach (Vector3 other in taken)
            if ((other - place).sqrMagnitude < spacing * spacing)
                return false;
        foreach (Portal portal in anchors.Portals)
            if ((portal.transform.position - place).sqrMagnitude < portalClearance * portalClearance)
                return false;
        foreach (Collider near in Physics.OverlapSphere(place, obstacleClearance, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            if (near is not TerrainCollider)
                return false;
        // The sea trigger extends over dry beach. Only solid overhead geometry blocks a node.
        if (Physics.Raycast(place + Vector3.up * 60f, Vector3.down, out RaycastHit above, 59f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && above.collider is not TerrainCollider)
            return false;

        var route = new NavMeshPath();
        return NavMesh.SamplePosition(place, out NavMeshHit end, NavMeshTolerance, NavMesh.AllAreas)
            && NavMesh.SamplePosition(centre, out NavMeshHit start, 8f, NavMesh.AllAreas)
            && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, route)
            && route.status == NavMeshPathStatus.PathComplete;
    }

    private static Transform RootOf(LevelAnchors anchors)
    {
        const string rootName = "ScatteredResources";
        Transform root = anchors.transform.Find(rootName);
        if (root == null)
        {
            root = new GameObject(rootName).transform;
            root.SetParent(anchors.transform);
            root.position = Vector3.zero;
        }
        return root;
    }

    private static ResourceArea CreateArea(Rule rule, Transform root)
    {
        var area = new GameObject(rule.Name).AddComponent<ResourceArea>();
        area.transform.SetParent(root);
        var data = new SerializedObject(area);
        SerializedProperty prefabs = data.FindProperty("stonePrefabs");
        prefabs.arraySize = rule.Prefabs.Length;
        for (int i = 0; i < rule.Prefabs.Length; i++)
            prefabs.GetArrayElementAtIndex(i).objectReferenceValue = rule.Prefabs[i];
        data.ApplyModifiedPropertiesWithoutUndo();
        return area;
    }

    private static void SetAreas(LevelAnchors anchors, List<ResourceArea> areas)
    {
        var data = new SerializedObject(anchors);
        SerializedProperty list = data.FindProperty("resourceAreas");
        list.arraySize = areas.Count;
        for (int i = 0; i < areas.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = areas[i];
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // The strongest layer painted at a point of the terrain.
    private class Biomes
    {
        private readonly TerrainLayer[] layers;
        private readonly float[,,] weights;

        public Biomes(Terrain terrain)
        {
            TerrainData data = terrain.terrainData;
            layers = data.terrainLayers;
            weights = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        }

        public TerrainLayer At(float x, float z)
        {
            int row = (int)(z * weights.GetLength(0));
            int column = (int)(x * weights.GetLength(1));
            int best = 0;
            for (int i = 1; i < layers.Length; i++)
                if (weights[row, column, i] > weights[row, column, best])
                    best = i;
            return layers[best];
        }
    }
}

[CustomEditor(typeof(ResourceScatterRules))]
public class ResourceScatterRulesEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        if (GUILayout.Button("Scatter over the open scene"))
            Debug.Log(((ResourceScatterRules)target).Scatter());
    }
}
