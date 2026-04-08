using UnityEngine;

public class PyramidBuilder : MonoBehaviour
{
    [Header("Giza Layout — Positions are World Space")]
    public Vector3 greatPosition    = new Vector3(-30f,  0f, -120f);
    public Vector3 khafrePosition   = new Vector3( 40f,  0f, -160f);
    public Vector3 menkaurePosition = new Vector3( 95f,  0f, -110f);

    [Header("Scales (X=width, Y=height, Z=depth)")]
    public Vector3 greatScale    = new Vector3(110f, 70f, 110f);
    public Vector3 khafreScale   = new Vector3( 90f, 60f,  90f);
    public Vector3 menkaureScale = new Vector3( 55f, 35f,  55f);

    [Header("Appearance")]
    public Color stoneColor  = new Color(0.86f, 0.74f, 0.50f);
    public Color shadowColor = new Color(0.70f, 0.58f, 0.38f);

    [ContextMenu("Build Pyramids")]
    public void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        SpawnPyramid("Pyramid_Great",    greatPosition,    greatScale,    stoneColor);
        SpawnPyramid("Pyramid_Khafre",   khafrePosition,   khafreScale,   stoneColor);
        SpawnPyramid("Pyramid_Menkaure", menkaurePosition, menkaureScale, shadowColor);
    }

    void SpawnPyramid(string objName, Vector3 pos, Vector3 scale, Color col)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(transform);

        // FIX 1: Position Y = 0 (flat on desert floor). Do NOT add half-height offset.
        // The mesh itself is built with base at Y=0 and apex at Y=1 (local space),
        // so Unity's scale will correctly stretch it upward from the ground.
        go.transform.position   = new Vector3(pos.x, 0f, pos.z);
        go.transform.localScale = scale;

        MeshFilter   mf = go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        MeshCollider mc = go.AddComponent<MeshCollider>();

        Mesh mesh     = BuildPyramidMesh();
        mf.sharedMesh = mesh;
        mc.sharedMesh = mesh;
        mc.convex     = false; // keep as concave for correct shadow casting

        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Standard");
        Material mat  = new Material(shader);
        mat.color = col;
        mr.sharedMaterial = mat;
    }

    // FIX 2: Mesh base sits at Y=0, apex at Y=1 (unit scale).
    // When Unity applies localScale (e.g. Y=70), the base stays at world Y=0
    // and the apex rises to world Y=70. No floating.
    Mesh BuildPyramidMesh()
    {
        // Base corners at Y=0, apex at Y=1
        Vector3 apex = new Vector3( 0f,   1f,  0f);
        Vector3 bFL  = new Vector3(-0.5f, 0f, -0.5f);
        Vector3 bFR  = new Vector3( 0.5f, 0f, -0.5f);
        Vector3 bBR  = new Vector3( 0.5f, 0f,  0.5f);
        Vector3 bBL  = new Vector3(-0.5f, 0f,  0.5f);

        // Each face gets its own verts so normals are sharp (flat shading).
        // Winding order: counter-clockwise when viewed from outside.
        Vector3[] verts = new Vector3[]
        {
            // Front face (facing -Z)
            bFL, apex, bFR,
            // Right face (facing +X)
            bFR, apex, bBR,
            // Back face (facing +Z)
            bBR, apex, bBL,
            // Left face (facing -X)
            bBL, apex, bFL,
            // Base — two triangles, winding faces downward (-Y)
            bFL, bFR, bBR,
            bFL, bBR, bBL,
        };

        int[] tris = new int[verts.Length];
        for (int i = 0; i < tris.Length; i++) tris[i] = i;

        Mesh mesh      = new Mesh();
        mesh.name      = "PyramidMesh";
        mesh.vertices  = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        DrawFootprint(greatPosition,    greatScale,    Color.yellow);
        DrawFootprint(khafrePosition,   khafreScale,   Color.cyan);
        DrawFootprint(menkaurePosition, menkaureScale, Color.green);
    }

    void DrawFootprint(Vector3 pos, Vector3 scale, Color col)
    {
        Gizmos.color = col;
        Vector3 half = new Vector3(scale.x * 0.5f, 0, scale.z * 0.5f);
        Vector3 a = new Vector3(pos.x - half.x, 0, pos.z - half.z);
        Vector3 b = new Vector3(pos.x + half.x, 0, pos.z - half.z);
        Vector3 c = new Vector3(pos.x + half.x, 0, pos.z + half.z);
        Vector3 d = new Vector3(pos.x - half.x, 0, pos.z + half.z);
        Vector3 apex = new Vector3(pos.x, scale.y, pos.z);
        Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c);
        Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
        Gizmos.DrawLine(a, apex); Gizmos.DrawLine(b, apex);
        Gizmos.DrawLine(c, apex); Gizmos.DrawLine(d, apex);
    }
#endif
}
