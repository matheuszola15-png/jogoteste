using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Cria malhas, materiais e personagens por código.
public static class Mk
{
    static Material baseStd, baseEmis, baseSprite;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    public static Mesh Cube, Sphere, Cylinder, Cone, Cone4, Rock, Ico, Oct, Quad, Disc, Strip, Arc;

    public static void Init()
    {
        baseStd = Resources.Load<Material>("Mat_Standard");
        baseEmis = Resources.Load<Material>("Mat_StandardEmissive");
        baseSprite = Resources.Load<Material>("Mat_Sprite");
        if (baseStd == null)
        {
            Shader sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
            baseStd = new Material(sh);
        }
        if (baseEmis == null) baseEmis = baseStd;
        if (baseSprite == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            baseSprite = sh != null ? new Material(sh) : baseStd;
        }

        Cube = PrimMesh(PrimitiveType.Cube);
        Sphere = PrimMesh(PrimitiveType.Sphere);
        Quad = PrimMesh(PrimitiveType.Quad);
        Cylinder = MakeCylinder(14);
        Cone = MakeCone(10);
        Cone4 = MakeCone(4);
        Ico = MakeIco(0f, 1);
        Rock = MakeIco(0.22f, 7);
        Oct = MakeOct();
        Disc = MakeDisc(40);
        Strip = MakeStrip();
        Arc = MakeArc(0.7f, 2.5f, 1.25f, 22);
    }

    static Mesh PrimMesh(PrimitiveType t)
    {
        GameObject go = GameObject.CreatePrimitive(t);
        Mesh m = go.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(go);
        return m;
    }

    // ---------- materiais ----------
    public static Material Mat(Color c, float smooth = 0.15f, float metal = 0f)
    {
        string k = "s" + ColorUtility.ToHtmlStringRGBA(c) + smooth + "_" + metal;
        Material m;
        if (cache.TryGetValue(k, out m)) return m;
        m = new Material(baseStd);
        m.color = c;
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        cache[k] = m;
        return m;
    }

    public static Material MatUnique(Color c, float smooth = 0.15f)
    {
        Material m = new Material(baseStd);
        m.color = c;
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", 0f);
        return m;
    }

    public static Material Emis(Color c, Color e)
    {
        string k = "e" + ColorUtility.ToHtmlStringRGBA(c) + ColorUtility.ToHtmlStringRGBA(e);
        Material m;
        if (cache.TryGetValue(k, out m)) return m;
        m = new Material(baseEmis);
        m.color = c;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", e);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        cache[k] = m;
        return m;
    }

    // Sem luz, transparente e dos dois lados (efeitos, barras, marcações no chão).
    public static Material Unlit(Color c, bool shared = true)
    {
        string k = "u" + ColorUtility.ToHtmlStringRGBA(c);
        Material m;
        if (shared && cache.TryGetValue(k, out m)) return m;
        m = new Material(baseSprite);
        m.color = c;
        if (shared) cache[k] = m;
        return m;
    }

    // ---------- objetos ----------
    public static Transform Part(Mesh mesh, Material mat, Transform parent, Vector3 pos, Vector3 scale, bool shadow = true)
    {
        GameObject go = new GameObject("p");
        Transform t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        r.receiveShadows = true;
        return t;
    }

    public static Transform Empty(Transform parent, Vector3 pos)
    {
        Transform t = new GameObject("g").transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    public static Texture2D NoiseTex(Color baseC)
    {
        const int N = 128;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, true, false);
        Color[] px = new Color[N * N];
        for (int i = 0; i < px.Length; i++) px[i] = baseC;
        float h, s, v;
        Color.RGBToHSV(baseC, out h, out s, out v);
        for (int i = 0; i < 1800; i++)
        {
            Color c = Color.HSVToRGB(Mathf.Repeat(h + Random.Range(-0.02f, 0.02f), 1f),
                Mathf.Clamp01(s + Random.Range(-0.06f, 0.06f)), Mathf.Clamp01(v + Random.Range(-0.09f, 0.09f)));
            int x0 = Random.Range(0, N), y0 = Random.Range(0, N), sz = Random.Range(1, 4);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                    px[((y0 + y) % N) * N + ((x0 + x) % N)] = c;
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true);
        return tex;
    }

    public static Transform Ground(Transform parent, Color c, float size, float rep)
    {
        Material m = new Material(baseStd);
        m.color = Color.white;
        m.mainTexture = NoiseTex(c);
        m.mainTextureScale = new Vector2(rep, rep);
        m.SetFloat("_Glossiness", 0.05f);
        Transform g = Part(Quad, m, parent, Vector3.zero, new Vector3(size, size, 1), false);
        g.localRotation = Quaternion.Euler(90, 0, 0);
        return g;
    }

    // ---------- personagens ----------
    public class Rig
    {
        public Transform root, body, torso, head, legL, legR, armL, armR;
        public Material shirt;
        public Color shirtBase;
    }

    static Material shoe;

    public static Rig Human(Color shirt, Color pants, Color skin, float scale, Transform parent)
    {
        if (shoe == null) shoe = Mat(D.Hex(0x1b1916));
        Rig r = new Rig();
        r.root = new GameObject("human").transform;
        r.root.SetParent(parent, false);
        r.body = Empty(r.root, Vector3.zero);
        r.body.localScale = Vector3.one * scale;
        Material sk = Mat(skin);
        Material pm = Mat(pants);
        r.shirt = MatUnique(shirt);
        r.shirtBase = shirt;
        r.torso = Part(Cube, r.shirt, r.body, new Vector3(0, 1.27f, 0), new Vector3(0.72f, 0.8f, 0.42f));
        Part(Cube, pm, r.body, new Vector3(0, 0.86f, 0), new Vector3(0.66f, 0.24f, 0.38f));
        r.head = Part(Sphere, sk, r.body, new Vector3(0, 1.9f, 0), new Vector3(0.42f, 0.47f, 0.42f));
        r.legL = Leg(r.body, -0.18f, pm);
        r.legR = Leg(r.body, 0.18f, pm);
        r.armL = Arm(r.body, -0.47f, r.shirt, sk);
        r.armR = Arm(r.body, 0.47f, r.shirt, sk);
        return r;
    }

    static Transform Leg(Transform body, float x, Material pm)
    {
        Transform p = Empty(body, new Vector3(x, 0.86f, 0));
        Part(Cube, pm, p, new Vector3(0, -0.42f, 0), new Vector3(0.26f, 0.84f, 0.3f));
        Part(Cube, shoe, p, new Vector3(0, -0.83f, 0.06f), new Vector3(0.28f, 0.14f, 0.42f));
        return p;
    }

    static Transform Arm(Transform body, float x, Material shirt, Material skin)
    {
        Transform p = Empty(body, new Vector3(x, 1.6f, 0));
        Part(Cube, shirt, p, new Vector3(0, -0.3f, 0), new Vector3(0.22f, 0.62f, 0.24f));
        Part(Cube, skin, p, new Vector3(0, -0.68f, 0), new Vector3(0.18f, 0.17f, 0.19f));
        return p;
    }

    public static void Walk(Rig h, float ph, float amt)
    {
        float a = Mathf.Sin(ph) * 43f * amt;
        h.legL.localEulerAngles = new Vector3(a, 0, 0);
        h.legR.localEulerAngles = new Vector3(-a, 0, 0);
        Vector3 p = h.body.localPosition;
        p.y = Mathf.Abs(Mathf.Sin(ph)) * 0.06f * amt;
        h.body.localPosition = p;
    }

    public static Transform AddGun(Transform arm)
    {
        Material gm = Mat(D.Hex(0x23272b), 0.5f, 0.6f);
        Part(Cube, gm, arm, new Vector3(0, -0.82f, 0.07f), new Vector3(0.1f, 0.42f, 0.17f));
        Part(Cube, gm, arm, new Vector3(0, -0.72f, -0.06f), new Vector3(0.08f, 0.18f, 0.1f));
        return Empty(arm, new Vector3(0, -1.08f, 0.07f));
    }

    // ---------- malhas ----------
    static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 center)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        Vector3 mid = (a + b + c) / 3f;
        if (Vector3.Dot(n, mid - center) < 0) { Vector3 tmp = b; b = c; c = tmp; }
        int k = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        t.Add(k); t.Add(k + 1); t.Add(k + 2);
    }

    static Mesh Finish(List<Vector3> v, List<int> t)
    {
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static Mesh MakeCone(int n)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        Vector3 top = new Vector3(0, 0.5f, 0), bot = new Vector3(0, -0.5f, 0), c = Vector3.zero;
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
            Tri(v, t, p0, top, p1, c);
            Tri(v, t, p0, p1, bot, new Vector3(0, 0, 0));
        }
        return Finish(v, t);
    }

    static Mesh MakeCylinder(int n)
    {
        // laterais suaves + tampas
        List<Vector3> v = new List<Vector3>();
        List<Vector3> nr = new List<Vector3>();
        List<int> t = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            v.Add(d * 0.5f + Vector3.down * 0.5f); nr.Add(d);
            v.Add(d * 0.5f + Vector3.up * 0.5f); nr.Add(d);
        }
        for (int i = 0; i < n; i++)
        {
            int k = i * 2;
            // vista de fora: k, k+1, k+2 deve ficar no sentido horário
            AddOriented(t, v, k, k + 1, k + 2, (v[k] + v[k + 1] + v[k + 2]) / 3f - new Vector3(0, (v[k].y + v[k + 1].y + v[k + 2].y) / 3f, 0));
            AddOriented(t, v, k + 1, k + 3, k + 2, (v[k + 1] + v[k + 3] + v[k + 2]) / 3f - new Vector3(0, (v[k + 1].y + v[k + 3].y + v[k + 2].y) / 3f, 0));
        }
        int topC = v.Count; v.Add(new Vector3(0, 0.5f, 0)); nr.Add(Vector3.up);
        int botC = v.Count; v.Add(new Vector3(0, -0.5f, 0)); nr.Add(Vector3.down);
        int ringT = v.Count;
        for (int i = 0; i <= n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0.5f, Mathf.Sin(a) * 0.5f)); nr.Add(Vector3.up);
        }
        int ringB = v.Count;
        for (int i = 0; i <= n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            v.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f)); nr.Add(Vector3.down);
        }
        for (int i = 0; i < n; i++)
        {
            AddOriented(t, v, topC, ringT + i, ringT + i + 1, Vector3.up);
            AddOriented(t, v, botC, ringB + i, ringB + i + 1, Vector3.down);
        }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetNormals(nr);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    static void AddOriented(List<int> t, List<Vector3> v, int a, int b, int c, Vector3 outward)
    {
        Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        if (Vector3.Dot(n, outward) < 0) { int tmp = b; b = c; c = tmp; }
        t.Add(a); t.Add(b); t.Add(c);
    }

    static readonly int[] icoF =
    {
        0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
        3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
    };

    static Mesh MakeIco(float jitter, int seed)
    {
        float g = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] p =
        {
            new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
            new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
            new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
        };
        Random.State st = Random.state;
        Random.InitState(seed);
        for (int i = 0; i < p.Length; i++) p[i] = p[i].normalized * 0.5f * (1f + Random.Range(-jitter, jitter));
        Random.state = st;
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        for (int i = 0; i < icoF.Length; i += 3) Tri(v, t, p[icoF[i]], p[icoF[i + 1]], p[icoF[i + 2]], Vector3.zero);
        return Finish(v, t);
    }

    static Mesh MakeOct()
    {
        Vector3[] p = { Vector3.up * 0.5f, Vector3.down * 0.5f, Vector3.right * 0.5f, Vector3.left * 0.5f, Vector3.forward * 0.5f, Vector3.back * 0.5f };
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        int[] ring = { 2, 4, 3, 5 };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = p[ring[i]], b = p[ring[(i + 1) % 4]];
            Tri(v, t, p[0], a, b, Vector3.zero);
            Tri(v, t, p[1], a, b, Vector3.zero);
        }
        return Finish(v, t);
    }

    // Disco no plano XZ, raio 1, virado pra cima.
    static Mesh MakeDisc(int n)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
            Vector3 c = Vector3.zero;
            Vector3 p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            int k = v.Count;
            v.Add(c); v.Add(p0); v.Add(p1);
            AddOriented(t, v, k, k + 1, k + 2, Vector3.up);
        }
        return Finish(v, t);
    }

    // Faixa no plano XZ: largura 1 (x de -0.5 a 0.5), comprimento 1 (z de 0 a 1).
    static Mesh MakeStrip()
    {
        List<Vector3> v = new List<Vector3> { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(0.5f, 0, 1), new Vector3(-0.5f, 0, 1) };
        List<int> t = new List<int>();
        AddOriented(t, v, 0, 1, 2, Vector3.up);
        AddOriented(t, v, 0, 2, 3, Vector3.up);
        return Finish(v, t);
    }

    // Arco do golpe de espada, no plano XZ, centrado na frente (+Z).
    static Mesh MakeArc(float r0, float r1, float half, int n)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float a = -half + 2 * half * i / n;
            v.Add(new Vector3(Mathf.Sin(a) * r0, 0, Mathf.Cos(a) * r0));
            v.Add(new Vector3(Mathf.Sin(a) * r1, 0, Mathf.Cos(a) * r1));
        }
        for (int i = 0; i < n; i++)
        {
            int k = i * 2;
            AddOriented(t, v, k, k + 1, k + 3, Vector3.up);
            AddOriented(t, v, k, k + 3, k + 2, Vector3.up);
        }
        return Finish(v, t);
    }
}
