using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates the racing circuit inside the open scene. The track is defined by a closed Catmull-Rom spline;
/// road, kerbs, lines, barriers, checkpoints, coins and obstacles are all offset from that centerline,
/// so the circuit is always connected and drivable. Called by ProjectBuilder.
/// </summary>
public static class TrackBuilder
{
    public struct Prefabs
    {
        public GameObject coin, nitro, cone, barrier, checkpoint;
    }

    public struct Result
    {
        public Vector2 spawnPosition;
        public float spawnAngle;     // z rotation for a car whose sprite faces UP
    }

    // ---------- Tweakable settings ----------
    const string RootName = "RacingTrack";
    const string MeshFolder = "Assets/Sprites/Track";
    const float TrackScale = 1.3f;
    const float RoadHalfWidth = 4.5f;
    const float KerbWidth = 0.6f;
    const float BarrierGap = 0.8f;
    const float BarrierWidth = 0.45f;
    const int SamplesPerSegment = 20;
    public const int CheckpointCount = 8;

    static readonly Vector2[] ControlPoints =
    {
        new Vector2(-24,-8), new Vector2(-8,-13), new Vector2(10,-13), new Vector2(24,-8),
        new Vector2(30,2),   new Vector2(22,10),  new Vector2(8,8),    new Vector2(-2,13),
        new Vector2(-16,14), new Vector2(-27,8),  new Vector2(-31,-1)
    };

    static float BarrierOffset { get { return RoadHalfWidth + KerbWidth + BarrierGap; } }

    static List<Vector2> pts = new List<Vector2>();
    static List<Vector2> tan = new List<Vector2>();
    static List<Vector2> nrm = new List<Vector2>();
    static Material mat;
    static Sprite circle;
    static Prefabs prefabs;

    public static Result Build(Material unlitMaterial, Sprite circleSprite, Prefabs prefabSet)
    {
        mat = unlitMaterial;
        circle = circleSprite;
        prefabs = prefabSet;

        SampleSpline();
        CheckCurvature();

        Transform root = new GameObject(RootName).transform;
        int n = pts.Count;

        BuildGround(root);

        BuildStrip("Road_Asphalt", root, -RoadHalfWidth, RoadHalfWidth,
            i => ((i / 4) % 2 == 0) ? new Color(0.20f, 0.20f, 0.22f) : new Color(0.22f, 0.22f, 0.24f), 0);

        System.Func<int, Color?> kerb = i => ((i / 3) % 2 == 0) ? new Color(0.85f, 0.1f, 0.1f) : Color.white;
        BuildStrip("Kerb_Left", root, RoadHalfWidth, RoadHalfWidth + KerbWidth, kerb, 1);
        BuildStrip("Kerb_Right", root, -(RoadHalfWidth + KerbWidth), -RoadHalfWidth, kerb, 1);

        BuildStrip("EdgeLine_Left", root, RoadHalfWidth - 0.53f, RoadHalfWidth - 0.35f, i => Color.white, 2);
        BuildStrip("EdgeLine_Right", root, -(RoadHalfWidth - 0.35f), -(RoadHalfWidth - 0.53f), i => Color.white, 2);
        BuildStrip("CenterLine", root, -0.08f, 0.08f,
            i => (i % 6 < 3) ? new Color(1f, 0.85f, 0.1f) : (Color?)null, 2);

        BuildStartLine(root);

        System.Func<int, Color?> barrier = i => ((i / 4) % 2 == 0) ? new Color(0.9f, 0.1f, 0.1f) : Color.white;
        float d = BarrierOffset;
        BuildStrip("TrackBarrier_Left", root, d, d + BarrierWidth, barrier, 5);
        BuildStrip("TrackBarrier_Right", root, -(d + BarrierWidth), -d, barrier, 5);
        BuildBarrierCollider("BarrierCollider_Left", root, d);
        BuildBarrierCollider("BarrierCollider_Right", root, -d);

        BuildGrandstandAndSigns(root);
        BuildTrees(root);
        BuildCheckpoints(root);
        BuildCollectibles(root);
        BuildObstacles(root);

        new GameObject("LapManager").AddComponent<LapManager>().transform.SetParent(root, false);

        Result result = new Result();
        result.spawnPosition = pts[0] - tan[0] * 4f;
        result.spawnAngle = Mathf.Atan2(tan[0].y, tan[0].x) * Mathf.Rad2Deg - 90f;
        return result;
    }

    // ---------- Spline ----------
    static Vector2 CP(int i)
    {
        int n = ControlPoints.Length;
        return ControlPoints[((i % n) + n) % n] * TrackScale;
    }

    static void SampleSpline()
    {
        pts.Clear(); tan.Clear(); nrm.Clear();
        int segs = ControlPoints.Length;
        for (int s = 0; s < segs; s++)
        {
            Vector2 p0 = CP(s - 1), p1 = CP(s), p2 = CP(s + 1), p3 = CP(s + 2);
            for (int k = 0; k < SamplesPerSegment; k++)
            {
                float t = k / (float)SamplesPerSegment;
                float t2 = t * t, t3 = t2 * t;
                pts.Add(0.5f * ((2f * p1) + (-p0 + p2) * t
                    + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                    + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        int n = pts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 t = (pts[(i + 1) % n] - pts[(i - 1 + n) % n]).normalized;
            tan.Add(t);
            nrm.Add(new Vector2(-t.y, t.x)); // left side of travel direction
        }
    }

    static void CheckCurvature()
    {
        int n = pts.Count;
        float minR = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = pts[(i - 1 + n) % n], b = pts[i], c = pts[(i + 1) % n];
            float area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * 0.5f;
            if (area < 1e-4f) continue;
            float r = (a - b).magnitude * (b - c).magnitude * (c - a).magnitude / (4f * area);
            if (r < minR) minR = r;
        }
        float needed = BarrierOffset + BarrierWidth + 0.5f;
        Debug.Log("[TrackBuilder] Minimum corner radius: " + minR.ToString("F1") + " (needs > " + needed.ToString("F1") + ")");
        if (minR < needed)
            Debug.LogWarning("[TrackBuilder] A corner is tight; the inner barrier may overlap. Increase TrackScale or edit ControlPoints.");
    }

    // ---------- Mesh helpers ----------
    static void AddQuad(List<Vector3> v, List<Color> c, List<int> t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color col)
    {
        int b = v.Count;
        v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
        for (int k = 0; k < 4; k++) c.Add(col);
        t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b + 2); t.Add(b + 1); t.Add(b + 3);
    }

    static void AddRect(List<Vector3> v, List<Color> c, List<int> t, Vector2 center, Vector2 tn, Vector2 nm, float hl, float hd, Color col)
    {
        AddQuad(v, c, t,
            center - tn * hl - nm * hd, center - tn * hl + nm * hd,
            center + tn * hl - nm * hd, center + tn * hl + nm * hd, col);
    }

    static GameObject MakeMeshObject(string name, Transform parent, List<Vector3> v, List<Color> c, List<int> t, int order)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.SetVertices(v);
        mesh.SetColors(c);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();

        string path = MeshFolder + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingOrder = order;
        return go;
    }

    static GameObject BuildStrip(string name, Transform parent, float dA, float dB, System.Func<int, Color?> colorAt, int order)
    {
        List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
        int n = pts.Count;
        for (int i = 0; i < n; i++)
        {
            Color? col = colorAt(i);
            if (!col.HasValue) continue;
            int j = (i + 1) % n;
            AddQuad(v, c, t,
                pts[i] + nrm[i] * dA, pts[i] + nrm[i] * dB,
                pts[j] + nrm[j] * dA, pts[j] + nrm[j] * dB, col.Value);
        }
        return MakeMeshObject(name, parent, v, c, t, order);
    }

    // ---------- Track parts ----------
    static void BuildGround(Transform parent)
    {
        List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
        const float tile = 8f; const int nx = 16, ny = 12;
        Vector2 origin = new Vector2(-nx * tile * 0.5f, -ny * tile * 0.5f);
        for (int x = 0; x < nx; x++)
            for (int y = 0; y < ny; y++)
            {
                Vector2 a = origin + new Vector2(x * tile, y * tile);
                Color col = ((x + y) % 2 == 0) ? new Color(0.25f, 0.55f, 0.25f) : new Color(0.22f, 0.50f, 0.22f);
                AddQuad(v, c, t, a, a + Vector2.up * tile, a + Vector2.right * tile, a + new Vector2(tile, tile), col);
            }
        MakeMeshObject("Ground_Grass", parent, v, c, t, -10);
    }

    static void BuildStartLine(Transform parent)
    {
        List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
        Vector2 o = pts[0], tn = tan[0], nm = nrm[0];
        const int cols = 12, rows = 2;
        float cw = (RoadHalfWidth * 2f) / cols, ch = 0.75f;
        for (int r = 0; r < rows; r++)
            for (int k = 0; k < cols; k++)
            {
                float x0 = -RoadHalfWidth + k * cw, y0 = -ch + r * ch;
                Color col = ((r + k) % 2 == 0) ? Color.white : Color.black;
                AddQuad(v, c, t,
                    o + nm * x0 + tn * y0, o + nm * (x0 + cw) + tn * y0,
                    o + nm * x0 + tn * (y0 + ch), o + nm * (x0 + cw) + tn * (y0 + ch), col);
            }
        MakeMeshObject("StartFinishLine", parent, v, c, t, 3);
    }

    static void BuildBarrierCollider(string name, Transform parent, float offset)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        EdgeCollider2D edge = go.AddComponent<EdgeCollider2D>();
        int n = pts.Count;
        Vector2[] loop = new Vector2[n + 1];
        for (int i = 0; i < n; i++) loop[i] = pts[i] + nrm[i] * offset;
        loop[n] = loop[0];
        edge.points = loop;
        edge.edgeRadius = 0.2f;
        go.AddComponent<ObstacleController>().SetDamage(5f); // walls hurt the car too (impact based)
    }

    static void BuildGrandstandAndSigns(Transform parent)
    {
        List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
        float outside = BarrierOffset + BarrierWidth;

        Vector2 center = pts[0] + nrm[0] * (outside + 4.5f);
        AddRect(v, c, t, center, tan[0], nrm[0], 8f, 2.6f, new Color(0.35f, 0.35f, 0.38f));
        for (int r = 0; r < 4; r++)
        {
            Vector2 rowC = center + nrm[0] * (-1.7f + r * 1.1f);
            Color seat = (r % 2 == 0) ? new Color(0.15f, 0.3f, 0.8f) : new Color(0.85f, 0.15f, 0.15f);
            AddRect(v, c, t, rowC, tan[0], nrm[0], 7.6f, 0.4f, seat);
        }

        int n = pts.Count;
        for (int k = 1; k <= 5; k++)
        {
            int i = k * n / 6;
            Vector2 p = pts[i] - nrm[i] * (outside + 1.3f);
            AddRect(v, c, t, p, tan[i], nrm[i], 1.7f, 0.5f, new Color(1f, 0.85f, 0.1f));
            AddRect(v, c, t, p, tan[i], nrm[i], 1.5f, 0.35f, new Color(0.1f, 0.2f, 0.6f));
        }
        MakeMeshObject("Decor_StandAndSigns", parent, v, c, t, 6);
    }

    static void BuildTrees(Transform parent)
    {
        Transform group = new GameObject("Trees_Bushes").transform;
        group.SetParent(parent, false);
        System.Random rng = new System.Random(7);
        float treeMin = BarrierOffset + BarrierWidth + 2.2f;
        int trees = 0, bushes = 0, tries = 0;

        while ((trees < 70 || bushes < 40) && tries < 4000)
        {
            tries++;
            Vector2 p = new Vector2(Range(rng, -55f, 55f), Range(rng, -36f, 36f));
            if (Vector2.Distance(p, pts[0]) < 14f) continue;
            float dist = NearestDist(p);

            bool makeTree = trees < 70 && (bushes >= 40 || rng.NextDouble() < 0.6);
            if (makeTree)
            {
                if (dist < treeMin) continue;
                float size = Range(rng, 2.4f, 3.6f);
                GameObject tree = new GameObject("Tree");
                tree.transform.SetParent(group, false);
                tree.transform.position = p;
                AddCircle(tree.transform, "Shadow", new Vector2(0.5f, -0.5f), size, new Color(0, 0, 0, 0.25f), 8);
                AddCircle(tree.transform, "Canopy", Vector2.zero, size, new Color(0.08f, 0.35f, 0.12f), 25);
                AddCircle(tree.transform, "Highlight", new Vector2(-0.2f, 0.2f), size * 0.6f, new Color(0.15f, 0.5f, 0.2f), 26);
                trees++;
            }
            else
            {
                if (dist < BarrierOffset + BarrierWidth + 1.0f) continue;
                float size = Range(rng, 1.2f, 1.8f);
                GameObject bush = new GameObject("Bush");
                bush.transform.SetParent(group, false);
                bush.transform.position = p;
                AddCircle(bush.transform, "Body", Vector2.zero, size, new Color(0.2f, 0.55f, 0.2f), 9);
                AddCircle(bush.transform, "Highlight", new Vector2(-0.1f, 0.1f), size * 0.55f, new Color(0.3f, 0.65f, 0.3f), 10);
                bushes++;
            }
        }
    }

    static void BuildCheckpoints(Transform parent)
    {
        Transform group = new GameObject("Checkpoints").transform;
        group.SetParent(parent, false);
        int n = pts.Count;
        for (int k = 0; k < CheckpointCount; k++)
        {
            int i = Mathf.RoundToInt(k * n / (float)CheckpointCount) % n;
            GameObject go = Instance(prefabs.checkpoint, group);
            go.name = "Checkpoint_" + k;
            go.transform.position = pts[i];
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(nrm[i].y, nrm[i].x) * Mathf.Rad2Deg); // local X = across the road

            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(BarrierOffset * 2f, 1.5f); // spans barrier to barrier: no cutting corners

            Checkpoint cp = go.GetComponent<Checkpoint>();
            cp.index = k;
            cp.isStartFinish = (k == 0);
        }
    }

    // Layout: the lap is split into 9 sections; each has coins first, then an obstacle group or a nitro pickup.
    static Vector2 OnTrack(int index, float lateral)
    {
        int n = pts.Count;
        int i = ((index % n) + n) % n;
        return pts[i] + nrm[i] * lateral;
    }

    static void BuildCollectibles(Transform parent)
    {
        Transform coins = new GameObject("Coins").transform;
        coins.SetParent(parent, false);
        Transform nitros = new GameObject("NitroPickups").transform;
        nitros.SetParent(parent, false);

        int n = pts.Count;
        for (int g = 0; g < 9; g++)
        {
            int start = (int)(g * n / 9f) + 3;
            for (int j = 0; j < 6; j++) // a wavy line of 6 coins
            {
                GameObject coin = Instance(prefabs.coin, coins);
                coin.transform.position = OnTrack(start + j * 2, Mathf.Sin(j * 0.9f + g) * 2.2f);
            }
        }
        foreach (int g in new int[] { 2, 5, 8 })
        {
            GameObject nitro = Instance(prefabs.nitro, nitros);
            nitro.transform.position = OnTrack((int)(g * n / 9f) + 16, g % 2 == 0 ? 1.8f : -1.8f);
        }
    }

    static void BuildObstacles(Transform parent)
    {
        Transform group = new GameObject("Obstacles").transform;
        group.SetParent(parent, false);
        int n = pts.Count;

        // Cone slaloms (dynamic rigidbodies, they get knocked around)
        foreach (int g in new int[] { 0, 2, 4, 6 })
        {
            int start = (int)(g * n / 9f) + 18;
            for (int j = 0; j < 3; j++)
            {
                GameObject cone = Instance(prefabs.cone, group);
                cone.transform.position = OnTrack(start + j * 2, (j % 2 == 0 ? 2.5f : -2.5f));
            }
        }
        // Concrete barrier blocks partly blocking the road
        foreach (int g in new int[] { 1, 3, 5, 7 })
        {
            int i = ((int)(g * n / 9f) + 18) % n;
            GameObject block = Instance(prefabs.barrier, group);
            float side = (g % 4 == 1) ? 1f : -1f;
            block.transform.position = pts[i] + nrm[i] * side * 2.4f;
            block.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(nrm[i].y, nrm[i].x) * Mathf.Rad2Deg);
            block.transform.localScale = new Vector3(2.2f, 1.2f, 1f);
        }
    }

    // ---------- Utilities ----------
    static GameObject Instance(GameObject prefab, Transform parent)
    {
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    }

    static float Range(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

    static float NearestDist(Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i < pts.Count; i++)
        {
            float d = (pts[i] - p).sqrMagnitude;
            if (d < best) best = d;
        }
        return Mathf.Sqrt(best);
    }

    static void AddCircle(Transform parent, string name, Vector2 localPos, float diameter, Color color, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * diameter;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = circle;
        sr.sharedMaterial = mat;
        sr.color = color;
        sr.sortingOrder = order;
    }
}
