using System.Collections.Generic;
using UnityEngine;

// Missões: cenário, jogador, inimigos, chefe, combate e ondas.
public partial class Game
{
    enum ES { Chase, Wind, Rec, Aim, SlamW, ChargeW, Charge, BurstW }
    enum LS { Between, Wave, ToBoss, Boss, BossDead, Clear, Dead }

    class Enemy
    {
        public bool boss, dead, phase2, second, hitDone;
        public int type;
        public Mk.Rig h;
        public Vector3 pos, kb, cdir;
        public float hp, max, spd, dmg, range, cdMax, cd, t, rise, riseMax, flash, stagger, deadT, scale = 1f, walk, face, strafe = 1f;
        public ES st;
        public Transform bar, barFill, tele;
        public Material teleMat;
    }

    class Proj { public Transform t; public Vector3 v; public float life, dmg; }
    class Pick { public int k, amt; public Transform t; public Vector3 pos, v; public float age; }
    class Fx { public Transform t; public Vector3 v; public float life, max, a0; public bool grav; public Material mat; }
    struct Col { public float x, z, r; public Col(float x, float z, float r) { this.x = x; this.z = z; this.r = r; } }

    const float ARENA = 30f;
    const int MAG = 12;

    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<Proj> projs = new List<Proj>();
    readonly List<Pick> picks = new List<Pick>();
    readonly List<Fx> fxs = new List<Fx>();
    readonly List<Col> cols = new List<Col>();
    readonly List<Transform> fires = new List<Transform>();

    // jogador
    Mk.Rig pr;
    Transform muzzle;
    Vector3 pPos, pKb, dodgeDir;
    float pFace, hp, maxHp, reloadT, fireCD, shootT, swing, swingCD, swingFace, comboT, lunge, dodgeT, dodgeCD, iframe, walkPh, aimK, deathRot;
    int ammo, combo;
    bool swingHit, pDead;

    // câmera e efeitos
    float yaw, pitch, shake, hurtT, slowT, hitT;

    // fase
    int phaseIdx, wave;
    D.PhaseDef P;
    LS ls;
    float lt, qT;
    readonly List<int> queue = new List<int>();
    readonly int[] run = new int[4];
    Enemy bossE;

    Material bloodM, sparkM, dustM, projM;

    float Mult() { return 1f + 0.25f * save.b[0]; }

    void BuildPlayer()
    {
        pr = Mk.Human(D.Hex(0x2e5f66), D.Hex(0x2a2d33), D.Hex(0xd2a07e), 1f, null);
        Mk.Part(Mk.Sphere, Mk.Mat(D.Hex(0x2a1d14)), pr.body, new Vector3(0, 1.98f, -0.02f), new Vector3(0.44f, 0.3f, 0.44f));
        Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0x4a3a28)), pr.body, new Vector3(0, 1.3f, -0.3f), new Vector3(0.5f, 0.6f, 0.22f));
        Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0x1d3c41)), pr.body, new Vector3(0, 1.55f, 0), new Vector3(0.78f, 0.14f, 0.46f));
        muzzle = Mk.AddGun(pr.armR);
        Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0xd8dde2), 0.8f, 0.9f), pr.armL, new Vector3(0, -1.25f, 0), new Vector3(0.05f, 1.05f, 0.13f));
        Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0xb08a3a), 0.6f, 0.7f), pr.armL, new Vector3(0, -0.77f, 0), new Vector3(0.09f, 0.06f, 0.36f));
        pr.root.gameObject.SetActive(false);
        bloodM = Mk.Unlit(D.Hex(0x8a1a12));
        sparkM = Mk.Unlit(D.Hex(0xffb050));
        dustM = Mk.Unlit(D.Hex(0x8a7a68));
        projM = Mk.Emis(D.Hex(0xffa040), D.Hex(0xff7a10) * 2f);
    }

    // ---------------- cenário ----------------
    static void ClearChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
    }

    void ClearLevel()
    {
        ClearChildren(lvlRoot);
        enemies.Clear(); projs.Clear(); picks.Clear(); fxs.Clear(); cols.Clear(); fires.Clear();
        queue.Clear();
        bossE = null;
    }

    void Tree(Transform par, float x, float z, float s, bool dead)
    {
        Material tr = Mk.Mat(D.Hex(0x4f3522));
        Mk.Part(Mk.Cylinder, tr, par, new Vector3(x, 1.3f * s, z), new Vector3(0.36f * s, 2.6f * s, 0.36f * s));
        if (dead)
        {
            Transform b = Mk.Part(Mk.Cylinder, tr, par, new Vector3(x + 0.4f * s, 2.4f * s, z), new Vector3(0.15f * s, 1.2f * s, 0.15f * s));
            b.localRotation = Quaternion.Euler(0, 0, -45);
            return;
        }
        int[] cs = { 0x34492a, 0x3d5230, 0x2c3f25 };
        Material lf = Mk.Mat(D.Hex(cs[Random.Range(0, 3)]));
        Mk.Part(Mk.Cone, lf, par, new Vector3(x, 3.4f * s, z), new Vector3(2.6f * s, 3.2f * s, 2.6f * s));
        Mk.Part(Mk.Cone, lf, par, new Vector3(x, 4.9f * s, z), new Vector3(1.8f * s, 2.4f * s, 1.8f * s));
    }

    void RockAt(Transform par, float x, float z, float s, int c)
    {
        Transform m = Mk.Part(Mk.Rock, Mk.Mat(D.Hex(c), 0.1f), par, new Vector3(x, s * 0.3f, z), new Vector3(s, s * 0.75f, s * 1.1f));
        m.localRotation = Quaternion.Euler(0, R(0, 360), 0);
    }

    void Pillar(float x, float z, float h, int c, float r)
    {
        Mk.Part(Mk.Cylinder, Mk.Mat(D.Hex(c)), lvlRoot, new Vector3(x, h / 2f, z), new Vector3(r, h, r));
        Mk.Part(Mk.Cube, Mk.Mat(D.Hex(c)), lvlRoot, new Vector3(x, 0.15f, z), new Vector3(r * 1.4f, 0.3f, r * 1.4f));
    }

    void WallSeg(float x, float z, float w, float h, float rotDeg, int c)
    {
        Transform m = Mk.Part(Mk.Cube, Mk.Mat(D.Hex(c)), lvlRoot, new Vector3(x, h / 2f, z), new Vector3(w, h, 0.7f));
        m.localRotation = Quaternion.Euler(0, rotDeg, 0);
    }

    void Brazier(float x, float z)
    {
        Mk.Part(Mk.Cylinder, Mk.Mat(D.Hex(0x2a2624), 0.4f, 0.5f), lvlRoot, new Vector3(x, 0.6f, z), new Vector3(0.5f, 1.2f, 0.5f));
        Transform f = Mk.Part(Mk.Cone, Mk.Emis(D.Hex(0xff7a2f), D.Hex(0xff5a10) * 2.5f), lvlRoot, new Vector3(x, 1.5f, z), new Vector3(0.5f, 0.8f, 0.5f), false);
        fires.Add(f);
    }

    Vector2 RingPos(int i, int n, float r0, float r1)
    {
        float a = i / (float)n * Mathf.PI * 2f + R(-0.1f, 0.1f), r = R(r0, r1);
        return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
    }

    delegate void PlaceFn(float x, float z);
    void Inner(int n, PlaceFn fn)
    {
        for (int i = 0; i < n; i++)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                float a = R(0, Mathf.PI * 2), r = R(8, 25);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                bool ok = true;
                foreach (Col c in cols) if (Mathf.Sqrt((c.x - x) * (c.x - x) + (c.z - z) * (c.z - z)) < c.r + 4f) { ok = false; break; }
                if (ok) { fn(x, z); break; }
            }
        }
    }

    void SetAtmosphere(Color sky, Color ground, Color sunC, float sunI, float fogStart, float fogEnd, Vector3 sunEuler)
    {
        cam.backgroundColor = sky;
        RenderSettings.fogColor = sky;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        RenderSettings.ambientSkyColor = Color.Lerp(sky, Color.white, 0.25f) * 0.85f;
        RenderSettings.ambientEquatorColor = sky * 0.6f;
        RenderSettings.ambientGroundColor = ground * 0.5f;
        sun.color = sunC;
        sun.intensity = sunI;
        sun.transform.rotation = Quaternion.Euler(sunEuler);
    }

    void BuildLevel(int i)
    {
        ClearLevel();
        D.PhaseDef p = D.Phases[i];
        SetAtmosphere(p.sky, p.ground, p.sun, p.sunI, 22f, 85f, new Vector3(48, -35, 0));
        Mk.Ground(lvlRoot, p.ground, 260, 52);
        if (p.deco == D.DECO_FOREST)
        {
            for (int k = 0; k < 90; k++) { Vector2 q = RingPos(k, 90, 32, 75); Tree(lvlRoot, q.x, q.y, R(0.9f, 1.5f), Random.value < 0.25f); }
            for (int k = 0; k < 40; k++) { Vector2 q = RingPos(k, 40, 30.5f, 33); RockAt(lvlRoot, q.x, q.y, R(1.2f, 2.4f), 0x6d665c); }
            Inner(7, (x, z) =>
            {
                if (Random.value < 0.55f) { Tree(lvlRoot, x, z, R(0.9f, 1.2f), Random.value < 0.3f); cols.Add(new Col(x, z, 0.6f)); }
                else { RockAt(lvlRoot, x, z, R(1.6f, 2.6f), 0x777068); cols.Add(new Col(x, z, 1.1f)); }
            });
        }
        else if (p.deco == D.DECO_RUINS)
        {
            for (int k = 0; k < 26; k++)
            {
                Vector2 q = RingPos(k, 26, 31, 50);
                if (Random.value < 0.5f) Pillar(q.x, q.y, R(2, 7), 0x9b9184, R(0.7f, 1f));
                else WallSeg(q.x, q.y, R(3, 7), R(1.5f, 4), R(0, 180), 0x8a8072);
            }
            for (int k = 0; k < 50; k++) { Vector2 q = RingPos(k, 50, 30.5f, 34); RockAt(lvlRoot, q.x, q.y, R(1, 2), 0x857a6c); }
            for (int k = 0; k < 30; k++) { Vector2 q = RingPos(k, 30, 40, 80); Tree(lvlRoot, q.x, q.y, R(0.8f, 1.3f), true); }
            Inner(8, (x, z) =>
            {
                if (Random.value < 0.5f) { Pillar(x, z, R(1.2f, 5f), 0x9b9184, 0.8f); cols.Add(new Col(x, z, 0.9f)); }
                else { float w = R(2.5f, 4f); WallSeg(x, z, w, R(1.2f, 2.2f), 0, 0x8a8072); cols.Add(new Col(x - w / 4f, z, 0.9f)); cols.Add(new Col(x + w / 4f, z, 0.9f)); }
            });
        }
        else
        {
            for (int k = 0; k < 16; k++)
            {
                float a = k / 16f * Mathf.PI * 2f;
                WallSeg(Mathf.Cos(a) * 34, Mathf.Sin(a) * 34, 13.5f, R(7, 9), -a * Mathf.Rad2Deg + 90f, 0x3a3332);
            }
            for (int k = 0; k < 10; k++)
            {
                float a = k / 10f * Mathf.PI * 2f + 0.3f;
                Pillar(Mathf.Cos(a) * 27, Mathf.Sin(a) * 27, 8, 0x4a4240, 1.2f);
                cols.Add(new Col(Mathf.Cos(a) * 27, Mathf.Sin(a) * 27, 1.3f));
                Brazier(Mathf.Cos(a) * 24.5f, Mathf.Sin(a) * 24.5f);
                cols.Add(new Col(Mathf.Cos(a) * 24.5f, Mathf.Sin(a) * 24.5f, 0.6f));
            }
            for (int k = 0; k < 40; k++) { Vector2 q = RingPos(k, 40, 29, 32); RockAt(lvlRoot, q.x, q.y, R(0.8f, 1.6f), 0x4e4644); }
            Inner(4, (x, z) => { RockAt(lvlRoot, x, z, R(1.6f, 2.4f), 0x4e4644); cols.Add(new Col(x, z, 1f)); });
        }
    }

    // ---------------- início e fim ----------------
    void StartPhase(int i)
    {
        cityRoot.gameObject.SetActive(false);
        lvlRoot.gameObject.SetActive(true);
        fireL.intensity = 0f;
        SetFullViewport();
        BuildLevel(i);
        phaseIdx = i;
        P = D.Phases[i];
        maxHp = 100 + 25 * save.b[1];
        hp = maxHp;
        pPos = Vector3.zero; pKb = Vector3.zero;
        ammo = MAG; reloadT = 0; pDead = false; dodgeT = swing = iframe = lunge = 0; pFace = 0; deathRot = 0;
        fireCD = shootT = swingCD = comboT = dodgeCD = 0; aimK = 0; combo = 0; swingHit = true;
        pr.root.gameObject.SetActive(true);
        pr.body.localRotation = Quaternion.identity;
        pr.body.localScale = Vector3.one;
        yaw = 0; pitch = -0.12f; shake = hurtT = slowT = hitT = 0;
        wave = 0; ls = LS.Between; lt = 1.2f; qT = 0;
        for (int k = 0; k < 4; k++) run[k] = 0;
        inp.touchAimToggle = false;
        state = St.Play;
        Time.timeScale = 1f;
        Banner(P.name, "Prepare-se");
        ShowHint();
    }

    void NextWave()
    {
        wave++;
        ls = LS.Wave;
        int mel = 3 + phaseIdx + wave;
        int rng = (phaseIdx > 0 || wave > 1) ? (wave - 1 + phaseIdx) : 0;
        queue.Clear();
        for (int k = 0; k < mel; k++) queue.Add(D.RAIDER);
        for (int k = 0; k < rng; k++) queue.Insert(Random.Range(0, queue.Count + 1), D.GUNNER);
        qT = 0.2f;
        Banner("Onda " + wave + " de " + P.waves, wave == P.waves && P.boss ? "Depois dela, o chefe" : "");
    }

    int AliveCount()
    {
        int n = queue.Count;
        foreach (Enemy e in enemies) if (!e.dead) n++;
        return n;
    }

    void PhaseEnd(bool won)
    {
        int[] g = new int[4];
        if (won)
        {
            float farm = 1f + 0.25f * save.b[2];
            for (int k = 0; k < 4; k++) run[k] += Mathf.RoundToInt(P.bonus[k] * farm);
            for (int k = 0; k < 4; k++) g[k] = run[k];
            if (!save.cleared.Contains(phaseIdx)) save.cleared.Add(phaseIdx);
            save.unlocked = Mathf.Max(save.unlocked, Mathf.Min(D.Phases.Length, phaseIdx + 2));
        }
        else for (int k = 0; k < 4; k++) g[k] = run[k] / 2;
        for (int k = 0; k < 4; k++) save.res[k] += g[k];
        save.Save();
        resGain = g;
        resTitle = won ? "Missão cumprida" : (ls == LS.Dead ? "Você caiu" : "Missão abandonada");
        resSub = won ? (phaseIdx < D.Phases.Length - 1 ? "Recursos entregues à vila. A próxima missão foi liberada." : "Recursos entregues à vila.")
                     : "Você voltou com metade do que coletou.";
        Time.timeScale = 1f;
        state = St.Result;
        FreeCursor();
        if (won) sfx.Play(Sfx.Win, 0.7f);
    }

    void PauseGame()
    {
        if (state != St.Play) return;
        state = St.Pause;
        Time.timeScale = 0f;
        FreeCursor();
    }

    void Resume()
    {
        state = St.Play;
        Time.timeScale = 1f;
        showHelp = false;
    }

    void Abandon()
    {
        state = St.Play;
        PhaseEnd(false);
    }

    // ---------------- inimigos ----------------
    Vector2 SpawnPos()
    {
        for (int k = 0; k < 20; k++)
        {
            float a = R(0, Mathf.PI * 2), r = R(22, 27.5f);
            float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            if (new Vector2(x - pPos.x, z - pPos.z).magnitude < 11f) continue;
            bool ok = true;
            foreach (Col c in cols) if (new Vector2(c.x - x, c.z - z).magnitude < c.r + 1f) { ok = false; break; }
            if (ok) return new Vector2(x, z);
        }
        return new Vector2(0, -25);
    }

    Transform MakeBar(out Transform fill)
    {
        Transform bar = Mk.Empty(lvlRoot, Vector3.zero);
        Mk.Part(Mk.Quad, Mk.Unlit(new Color(0.07f, 0.07f, 0.07f, 0.7f)), bar, Vector3.zero, new Vector3(0.9f, 0.09f, 1f), false);
        fill = Mk.Empty(bar, new Vector3(-0.45f, 0, -0.01f));
        Mk.Part(Mk.Quad, Mk.Unlit(D.Hex(0xe8402f)), fill, new Vector3(0.5f, 0, 0), new Vector3(1f, 0.09f, 1f), false);
        bar.gameObject.SetActive(false);
        return bar;
    }

    void SpawnEnemy(int type)
    {
        D.EnemyDef d = D.Enemies[type];
        float mul = P.mul;
        Mk.Rig h = Mk.Human(d.shirt, d.pants, D.Hex(0xb98d6d), 1f, lvlRoot);
        if (type == D.RAIDER)
        {
            Mk.Part(Mk.Sphere, Mk.Mat(D.Hex(0x5a1a14)), h.body, new Vector3(0, 1.95f, 0), new Vector3(0.45f, 0.3f, 0.45f));
            Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0x6b6b6b), 0.6f, 0.7f), h.armR, new Vector3(0, -0.95f, 0.1f), new Vector3(0.07f, 0.6f, 0.16f));
        }
        else
        {
            Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0x3a3f22)), h.body, new Vector3(0, 1.97f, 0), new Vector3(0.5f, 0.2f, 0.5f));
            Mk.AddGun(h.armR);
        }
        Vector2 sp = SpawnPos();
        Enemy e = new Enemy();
        e.type = type; e.h = h;
        e.pos = new Vector3(sp.x, 0, sp.y);
        e.hp = e.max = d.hp * mul;
        e.spd = d.spd * R(0.9f, 1.1f);
        e.dmg = Mathf.Round(d.dmg * (1f + (mul - 1f) * 0.6f));
        e.range = d.range; e.cdMax = d.cd; e.cd = R(0.5f, 1.5f);
        e.st = ES.Chase; e.rise = e.riseMax = 0.7f; e.walk = R(0, 6);
        e.strafe = Random.value < 0.5f ? 1f : -1f;
        e.bar = MakeBar(out e.barFill);
        h.root.position = new Vector3(sp.x, -2.2f, sp.y);
        enemies.Add(e);
    }

    void SpawnBoss()
    {
        Mk.Rig h = Mk.Human(D.Hex(0x3a2f2f), D.Hex(0x1e1a1a), D.Hex(0x6b5a50), 2.6f, lvlRoot);
        Material horn = Mk.Mat(D.Hex(0x8a8478), 0.5f, 0.6f);
        Mk.Part(Mk.Cone, horn, h.body, new Vector3(-0.48f, 1.78f, 0), new Vector3(0.22f, 0.5f, 0.22f)).localRotation = Quaternion.Euler(0, 0, 28);
        Mk.Part(Mk.Cone, horn, h.body, new Vector3(0.48f, 1.78f, 0), new Vector3(0.22f, 0.5f, 0.22f)).localRotation = Quaternion.Euler(0, 0, -28);
        Material eye = Mk.Emis(D.Hex(0xff3020), D.Hex(0xff2010) * 3f);
        Mk.Part(Mk.Sphere, eye, h.body, new Vector3(-0.09f, 1.95f, 0.19f), new Vector3(0.07f, 0.05f, 0.04f), false);
        Mk.Part(Mk.Sphere, eye, h.body, new Vector3(0.09f, 1.95f, 0.19f), new Vector3(0.07f, 0.05f, 0.04f), false);
        Mk.Part(Mk.Cylinder, Mk.Mat(D.Hex(0x4a3524)), h.armR, new Vector3(0, -1.15f, 0.05f), new Vector3(0.24f, 1.1f, 0.24f));
        Mk.Part(Mk.Sphere, Mk.Mat(D.Hex(0x3a3a3a), 0.5f, 0.5f), h.armR, new Vector3(0, -1.75f, 0.05f), new Vector3(0.5f, 0.5f, 0.5f));
        Enemy b = new Enemy();
        b.boss = true; b.h = h; b.scale = 2.6f;
        b.pos = new Vector3(0, 0, 18);
        b.hp = b.max = 1100f * P.mul / 1.5f;
        b.spd = 2.5f; b.dmg = 28; b.st = ES.Chase; b.t = 2.5f; b.rise = b.riseMax = 1.6f;
        h.root.position = new Vector3(0, -6f, 18);
        enemies.Add(b);
        bossE = b;
        ls = LS.Boss;
        Banner("O Colosso despertou", "Desvie dos ataques marcados no chão");
        sfx.Play(Sfx.Boom);
        shake = 0.6f;
    }

    Vector3 Center(Enemy e) { return new Vector3(e.pos.x, 1.25f * e.scale, e.pos.z); }

    // ---------------- efeitos ----------------
    void Sparks(Vector3 p, int n, Material m, float spd)
    {
        for (int k = 0; k < n; k++)
        {
            Transform s = Mk.Part(Mk.Cube, m, lvlRoot, p, Vector3.one * R(0.05f, 0.12f), false);
            Fx f = new Fx { t = s, v = new Vector3(R(-1, 1), R(0.3f, 1.4f), R(-1, 1)) * spd, life = R(0.25f, 0.5f), grav = true };
            fxs.Add(f);
        }
    }

    void Tracer(Vector3 a, Vector3 b)
    {
        Material m = Mk.Unlit(new Color(1f, 0.88f, 0.6f, 0.9f), false);
        float len = Vector3.Distance(a, b);
        Transform t = Mk.Part(Mk.Cube, m, lvlRoot, (a + b) * 0.5f, new Vector3(0.035f, 0.035f, len), false);
        t.rotation = Quaternion.LookRotation(b - a);
        fxs.Add(new Fx { t = t, life = 0.07f, max = 0.07f, mat = m, a0 = 0.9f });
    }

    void SwingTrail(float face, int c)
    {
        Material m = Mk.Unlit(c == 2 ? new Color(1f, 0.63f, 0.38f, 0.55f) : new Color(1f, 1f, 1f, 0.5f), false);
        Transform h = Mk.Empty(lvlRoot, new Vector3(pPos.x, c == 0 ? 1.5f : 1.15f, pPos.z));
        h.rotation = Quaternion.Euler(c == 0 ? -28f : 0f, face * Mathf.Rad2Deg, c == 1 ? 14f : 0f);
        if (c == 2) h.localScale = Vector3.one * 1.25f;
        Mk.Part(Mk.Arc, m, h, Vector3.zero, Vector3.one, false);
        fxs.Add(new Fx { t = h, life = 0.18f, max = 0.18f, mat = m, a0 = 0.55f });
    }

    Transform Tele(bool ring, Vector3 at, float r, float len, out Material m)
    {
        m = Mk.Unlit(new Color(1f, 0.16f, 0.06f, 0.3f), false);
        Transform t = Mk.Part(ring ? Mk.Disc : Mk.Strip, m, lvlRoot, new Vector3(at.x, 0.06f, at.z), ring ? new Vector3(r, 1, r) : new Vector3(r, 1, len), false);
        return t;
    }

    // ---------------- combate ----------------
    static float RaySphere(Vector3 o, Vector3 d, Vector3 c, float r)
    {
        Vector3 oc = o - c;
        float b = Vector3.Dot(oc, d), cc = oc.sqrMagnitude - r * r, h = b * b - cc;
        if (h < 0) return -1f;
        float t = -b - Mathf.Sqrt(h);
        return t > 0 ? t : -1f;
    }

    void Fire()
    {
        ammo--;
        fireCD = 0.15f;
        shootT = 0.6f;
        sfx.Play(Sfx.Shot, 0.8f);
        flashL.intensity = 4f;
        flashL.transform.position = muzzle.position;
        Vector3 o = cam.transform.position, d = cam.transform.forward;
        Enemy best = null;
        float bt = 1e9f;
        foreach (Enemy e in enemies)
        {
            if (e.dead || e.rise > 0) continue;
            float t = RaySphere(o, d, Center(e), 0.6f * e.scale);
            if (t > 0 && t < bt) { bt = t; best = e; }
        }
        if (best == null)
        {
            float ba = inp.dev == InputHub.Dev.Kb ? 0.05f : 0.14f;
            foreach (Enemy e in enemies)
            {
                if (e.dead || e.rise > 0) continue;
                Vector3 v = Center(e) - o;
                if (v.magnitude > 45f) continue;
                float a = Vector3.Angle(v, d) * Mathf.Deg2Rad;
                if (a < ba) { ba = a; best = e; }
            }
        }
        Vector3 end = best != null ? Center(best) + new Vector3(R(-0.15f, 0.15f), R(-0.2f, 0.3f), R(-0.15f, 0.15f)) : o + d * 60f;
        Tracer(muzzle.position, end);
        if (best != null)
        {
            Vector3 dir = new Vector3(d.x, 0, d.z).normalized;
            Damage(best, 12f * Mult(), dir, 2f);
            Sparks(end, 4, bloodM, 4f);
        }
        if (ammo <= 0) StartReload();
    }

    void StartReload()
    {
        if (reloadT > 0 || ammo >= MAG) return;
        reloadT = 1.25f;
    }

    void StartSwing()
    {
        combo = comboT > 0 ? (combo + 1) % 3 : 0;
        swing = 0.3f;
        swingCD = combo == 2 ? 0.5f : 0.32f;
        swingHit = false;
        comboT = 0.75f;
        Enemy tgt = null;
        float bd = 5.5f;
        foreach (Enemy e in enemies)
        {
            if (e.dead || e.rise > 0) continue;
            float d = new Vector2(e.pos.x - pPos.x, e.pos.z - pPos.z).magnitude - e.scale * 0.4f;
            if (d < bd) { bd = d; tgt = e; }
        }
        swingFace = tgt != null ? Mathf.Atan2(tgt.pos.x - pPos.x, tgt.pos.z - pPos.z) : yaw;
        pFace = swingFace;
        lunge = tgt != null && bd > 1.6f ? 0.13f : 0f;
        sfx.Play(Sfx.Swing, 0.8f);
        SwingTrail(swingFace, combo);
    }

    void Damage(Enemy e, float amt, Vector3 dir, float kb)
    {
        e.hp -= amt;
        e.flash = 0.1f;
        hitT = 0.12f;
        sfx.Play(Sfx.Hit, 0.6f);
        if (!e.boss)
        {
            e.kb += dir * kb;
            e.stagger = Mathf.Max(e.stagger, 0.22f);
            if (e.st == ES.Wind && kb > 4f) { e.st = ES.Rec; e.t = 0.5f; }
        }
        if (e.hp <= 0 && !e.dead) Kill(e);
    }

    void Kill(Enemy e)
    {
        e.dead = true;
        e.deadT = 0;
        if (e.bar != null) e.bar.gameObject.SetActive(false);
        if (e.tele != null) { Destroy(e.tele.gameObject); e.tele = null; }
        Sparks(Center(e), e.boss ? 30 : 10, bloodM, e.boss ? 9f : 5f);
        if (e.boss)
        {
            int[] mn = { 20, 20, 10, 1 }, mx = { 30, 30, 15, 1 };
            for (int k = 0; k < 4; k++) DropRes(k, RI(mn[k], mx[k]), e.pos);
            ls = LS.BossDead; lt = 2.4f; slowT = 1.2f;
            sfx.Play(Sfx.Boom); shake = 0.8f;
            Banner("Colosso derrotado", "Recolha o núcleo");
        }
        else
        {
            D.EnemyDef d = D.Enemies[e.type];
            for (int k = 0; k < 4; k++) DropRes(k, RI(d.dropMin[k], d.dropMax[k]), e.pos);
            if (Random.value < 0.35f) DropRes(D.COMIDA, RI(1, 2), e.pos);
            if (Random.value < 0.14f) AddPick(D.VIDA, 20, e.pos);
        }
    }

    void DropRes(int k, int n, Vector3 at)
    {
        while (n > 0)
        {
            int a = k == D.NUCLEO ? 1 : Mathf.Min(n, RI(1, 3));
            n -= a;
            AddPick(k, a, at);
        }
    }

    void AddPick(int k, int amt, Vector3 at)
    {
        Mesh mesh; Material m; Vector3 sc;
        switch (k)
        {
            case D.MADEIRA: mesh = Mk.Cube; m = Mk.Emis(D.Hex(0xb07a45), D.Hex(0x2a1606)); sc = new Vector3(0.34f, 0.24f, 0.24f); break;
            case D.METAL: mesh = Mk.Ico; m = Mk.Emis(D.Hex(0xb8c2cc), D.Hex(0x1a2026)); sc = Vector3.one * 0.32f; break;
            case D.COMIDA: mesh = Mk.Sphere; m = Mk.Emis(D.Hex(0x7fbf5a), D.Hex(0x14300c)); sc = Vector3.one * 0.3f; break;
            case D.NUCLEO: mesh = Mk.Oct; m = Mk.Emis(D.Hex(0xff4b3e), D.Hex(0xc81a10) * 2f); sc = new Vector3(0.55f, 0.75f, 0.55f); break;
            default: mesh = Mk.Cube; m = Mk.Emis(D.Hex(0xf2f2f2), D.Hex(0x40ff70)); sc = Vector3.one * 0.36f; break;
        }
        Vector3 p = new Vector3(at.x, 1f, at.z);
        Transform t = Mk.Part(mesh, m, lvlRoot, p, sc);
        picks.Add(new Pick { k = k, amt = amt, t = t, pos = p, v = new Vector3(R(-3, 3), R(4, 6), R(-3, 3)) });
    }

    void HurtPlayer(float dmg, Vector3 dir)
    {
        if (iframe > 0 || pDead || state != St.Play) return;
        hp -= dmg;
        iframe = 0.3f;
        hurtT = 0.5f;
        shake = Mathf.Max(shake, 0.25f);
        sfx.Play(Sfx.Hurt, 0.8f);
        pKb += dir * 7f;
        if (hp <= 0)
        {
            hp = 0; pDead = true;
            ls = LS.Dead; lt = 1.6f;
            Banner("Você caiu", "A vila fica com metade do que você coletou");
        }
    }

    void ShootProj(Vector3 from, Vector3 dir, float spd, float dmg, bool big)
    {
        Transform t = Mk.Part(Mk.Sphere, projM, lvlRoot, from, Vector3.one * (big ? 0.5f : 0.28f), false);
        projs.Add(new Proj { t = t, v = dir * spd, life = 4f, dmg = dmg });
    }

    void Collide(ref Vector3 p, float r)
    {
        foreach (Col c in cols)
        {
            float dx = p.x - c.x, dz = p.z - c.z, d = Mathf.Sqrt(dx * dx + dz * dz), m = c.r + r;
            if (d < m && d > 1e-4f) { p.x = c.x + dx / d * m; p.z = c.z + dz / d * m; }
        }
        float dd = Mathf.Sqrt(p.x * p.x + p.z * p.z);
        if (dd > ARENA - r) { p.x *= (ARENA - r) / dd; p.z *= (ARENA - r) / dd; }
    }

    // ---------------- atualização ----------------
    void UpdatePlay(float rdt)
    {
        if (slowT > 0) slowT -= rdt;
        float scale = slowT > 0 ? 0.35f : 1f;
        Time.timeScale = scale;
        float dt = rdt * scale;

        if (inp.pause) { PauseGame(); return; }

        bool aimHeld = inp.aim && !pDead;
        aimK += ((aimHeld ? 1f : 0f) - aimK) * Mathf.Min(1f, rdt * 12f);
        float slow = 1f - 0.45f * aimK;
        float sens = inp.dev == InputHub.Dev.Touch ? 2.6f / Screen.height : 0.0022f;
        yaw += (inp.stickLook.x * 2.7f * rdt + inp.lookDelta.x * sens) * slow;
        pitch += (inp.stickLook.y * 1.8f * rdt + inp.lookDelta.y * sens) * slow;
        pitch = Mathf.Clamp(pitch, -0.8f, 0.75f);

        Vector3 fwd = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        Vector3 rgt = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
        Vector3 dir = fwd * inp.move.y + rgt * inp.move.x;
        float mag = Mathf.Min(1f, dir.magnitude);
        if (mag > 0.01f) dir /= dir.magnitude;

        fireCD = Mathf.Max(0, fireCD - dt); swingCD = Mathf.Max(0, swingCD - dt); comboT = Mathf.Max(0, comboT - dt);
        dodgeCD = Mathf.Max(0, dodgeCD - dt); iframe = Mathf.Max(0, iframe - dt); shootT = Mathf.Max(0, shootT - dt);
        lunge = Mathf.Max(0, lunge - dt);
        if (reloadT > 0) { reloadT -= dt; if (reloadT <= 0) { reloadT = 0; ammo = MAG; } }

        if (!pDead)
        {
            if (inp.dodge && dodgeCD <= 0)
            {
                dodgeDir = mag > 0.1f ? dir : -fwd;
                dodgeT = 0.28f; dodgeCD = 0.7f; iframe = 0.38f; swing = 0;
                sfx.Play(Sfx.Swing, 0.5f);
            }
            Vector3 vel;
            if (dodgeT > 0) { dodgeT -= dt; vel = dodgeDir * 13f; pFace = Mathf.Atan2(dodgeDir.x, dodgeDir.z); }
            else if (lunge > 0) vel = new Vector3(Mathf.Sin(swingFace), 0, Mathf.Cos(swingFace)) * 12f;
            else vel = dir * ((6f - 2.8f * aimK) * (swing > 0 ? 0.4f : 1f) * mag);
            pPos += (vel + pKb) * dt;
            pKb *= Mathf.Pow(0.01f, dt);
            Collide(ref pPos, 0.45f);

            if (dodgeT <= 0)
            {
                if (swing > 0) pFace = AngLerp(pFace, swingFace, Mathf.Min(1f, dt * 20f));
                else if (aimK > 0.3f || shootT > 0) pFace = AngLerp(pFace, yaw, Mathf.Min(1f, dt * 18f));
                else if (mag > 0.1f) pFace = AngLerp(pFace, Mathf.Atan2(dir.x, dir.z), Mathf.Min(1f, dt * 12f));
            }

            if (inp.shoot && fireCD <= 0 && reloadT <= 0 && dodgeT <= 0) { if (ammo > 0) Fire(); else StartReload(); }
            if (inp.reload) StartReload();
            if (inp.melee && swingCD <= 0 && dodgeT <= 0) StartSwing();

            if (swing > 0)
            {
                swing -= dt;
                if (!swingHit && swing < 0.19f)
                {
                    swingHit = true;
                    Vector3 fv = new Vector3(Mathf.Sin(swingFace), 0, Mathf.Cos(swingFace));
                    bool heavy = combo == 2;
                    foreach (Enemy e in enemies)
                    {
                        if (e.dead || e.rise > 0) continue;
                        Vector3 v = new Vector3(e.pos.x - pPos.x, 0, e.pos.z - pPos.z);
                        float d = v.magnitude, reach = (heavy ? 3.3f : 2.8f) + e.scale * 0.45f;
                        if (d < reach)
                        {
                            v = d > 0.001f ? v / d : fv;
                            if (heavy || Vector3.Dot(fv, v) > 0.15f || d < 1.1f)
                            {
                                Damage(e, 24f * Mult() * (heavy ? 1.6f : 1f), v, heavy ? 9f : 5f);
                                Sparks(Center(e), 5, sparkM, 5f);
                            }
                        }
                    }
                }
            }

            // animação do jogador
            pr.root.position = new Vector3(pPos.x, 0, pPos.z);
            pr.root.rotation = Quaternion.Euler(0, pFace * Mathf.Rad2Deg, 0);
            walkPh += dt * (dodgeT > 0 ? 0 : mag * (10f - 3f * aimK));
            Mk.Walk(pr, walkPh, dodgeT > 0 ? 0 : mag);
            pr.body.localRotation = dodgeT > 0 ? Quaternion.Euler(30, 0, 0) : Quaternion.identity;
            pr.body.localScale = new Vector3(1, dodgeT > 0 ? 0.75f : 1f, 1);
            bool aiming = aimK > 0.3f || shootT > 0;
            pr.armR.localEulerAngles = aiming ? new Vector3(-90f - pitch * Mathf.Rad2Deg * 0.9f, 0, 0) : new Vector3(-Mathf.Sin(walkPh) * 28f * mag, 0, 0);
            if (swing > 0)
            {
                float t = 1f - swing / 0.3f;
                float ez = t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                if (combo == 0) pr.armL.localEulerAngles = new Vector3(-170f + ez * 195f, 0, 0);
                else if (combo == 1) pr.armL.localEulerAngles = new Vector3(-85f, -80f + ez * 160f, 0);
                else { pr.armL.localEulerAngles = new Vector3(-86f, -80f, 0); pr.body.localRotation = Quaternion.Euler(0, ez * 360f, 0); }
            }
            else pr.armL.localEulerAngles = new Vector3(Mathf.Sin(walkPh) * 28f * mag, 0, -5f);
            if (reloadT > 0) pr.armR.localEulerAngles = new Vector3(-50f, -20f, 0);
        }
        else
        {
            deathRot = Mathf.Min(90f, deathRot + dt * 170f);
            pr.root.rotation = Quaternion.Euler(-deathRot, pFace * Mathf.Rad2Deg, 0);
        }
        if (flashL.intensity > 0) flashL.intensity = Mathf.Max(0, flashL.intensity - dt * 60f);

        UpdateEnemies(dt);
        UpdateProjs(dt);
        UpdatePicks(dt);
        UpdateFx(dt);

        if (queue.Count > 0)
        {
            qT -= dt;
            int living = 0;
            foreach (Enemy e in enemies) if (!e.dead) living++;
            if (qT <= 0 && living < 12) { int ty = queue[0]; queue.RemoveAt(0); SpawnEnemy(ty); qT = 0.45f; }
        }
        switch (ls)
        {
            case LS.Wave:
                if (AliveCount() == 0)
                {
                    if (wave < P.waves) { ls = LS.Between; lt = 2.4f; }
                    else if (P.boss) { ls = LS.ToBoss; lt = 2.6f; Banner("O chão está tremendo…", ""); }
                    else { ls = LS.Clear; lt = 1.8f; Banner("Área limpa", ""); sfx.Play(Sfx.Win, 0.6f); }
                }
                break;
            case LS.Between: lt -= dt; if (lt <= 0) NextWave(); break;
            case LS.ToBoss: lt -= dt; shake = Mathf.Max(shake, 0.08f); if (lt <= 0) SpawnBoss(); break;
            case LS.BossDead: lt -= rdt; if (lt <= 0) { ls = LS.Clear; lt = 1.8f; sfx.Play(Sfx.Win, 0.6f); } break;
            case LS.Clear: lt -= rdt; if (lt <= 0) PhaseEnd(true); break;
            case LS.Dead: lt -= rdt; if (lt <= 0) PhaseEnd(false); break;
        }

        hitT = Mathf.Max(0, hitT - rdt);
        hurtT = Mathf.Max(0, hurtT - rdt);
        UpdateCam(rdt, rgt);
    }

    void FaceTo(Enemy e, float dt, float k)
    {
        float a = Mathf.Atan2(pPos.x - e.pos.x, pPos.z - e.pos.z);
        e.face = AngLerp(e.face, a, Mathf.Min(1f, dt * k));
    }

    void UpdateEnemies(float dt)
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy e = enemies[i];
            Mk.Rig h = e.h;
            if (e.dead)
            {
                e.deadT += dt;
                h.root.rotation = Quaternion.Euler(-Mathf.Min(1f, e.deadT * 3f) * 90f, e.face * Mathf.Rad2Deg, 0);
                if (e.deadT > 1.2f) h.root.position += Vector3.down * dt * (e.boss ? 1f : 0.8f);
                if (e.deadT > 2.6f)
                {
                    Destroy(h.root.gameObject);
                    if (e.bar != null) Destroy(e.bar.gameObject);
                    enemies.RemoveAt(i);
                }
                continue;
            }
            if (e.rise > 0)
            {
                e.rise -= dt;
                float depth = e.boss ? 6f : 2.2f;
                FaceTo(e, dt, 20f);
                h.root.position = new Vector3(e.pos.x, -depth * Mathf.Max(0, e.rise / e.riseMax), e.pos.z);
                h.root.rotation = Quaternion.Euler(0, e.face * Mathf.Rad2Deg, 0);
                continue;
            }

            float dx = pPos.x - e.pos.x, dz = pPos.z - e.pos.z;
            float dist = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dz * dz));
            float ux = dx / dist, uz = dz / dist;
            float mv = 0;
            e.cd -= dt;
            e.stagger -= dt;

            if (e.boss) mv = BossAI(e, dt, dist, ux, uz);
            else if (e.stagger <= 0 && !pDead)
            {
                if (e.type == D.RAIDER)
                {
                    if (e.st == ES.Wind)
                    {
                        e.t -= dt; FaceTo(e, dt, 4f);
                        h.armR.localEulerAngles = new Vector3(-150f, 0, 0);
                        if (e.t <= 0)
                        {
                            if (dist < e.range + 0.9f) HurtPlayer(e.dmg, new Vector3(ux, 0, uz));
                            e.st = ES.Rec; e.t = 0.45f;
                            h.armR.localEulerAngles = new Vector3(25f, 0, 0);
                        }
                    }
                    else if (e.st == ES.Rec) { e.t -= dt; if (e.t <= 0) e.st = ES.Chase; }
                    else
                    {
                        FaceTo(e, dt, 8f);
                        h.armR.localEulerAngles = Vector3.zero;
                        if (dist > e.range) mv = e.spd;
                        else if (e.cd <= 0) { e.st = ES.Wind; e.t = 0.42f; e.cd = e.cdMax; }
                    }
                }
                else
                {
                    FaceTo(e, dt, 8f);
                    if (e.st == ES.Aim)
                    {
                        e.t -= dt;
                        h.armR.localEulerAngles = new Vector3(-90f, 0, 0);
                        if (e.t <= 0)
                        {
                            Vector3 from = new Vector3(e.pos.x, 1.45f, e.pos.z);
                            Vector3 to = new Vector3(pPos.x, 1.2f, pPos.z);
                            ShootProj(from, (to - from).normalized, 13f, e.dmg, false);
                            e.st = ES.Chase; e.cd = e.cdMax * R(0.8f, 1.25f);
                        }
                    }
                    else
                    {
                        h.armR.localEulerAngles = Vector3.zero;
                        if (dist > 13f) mv = e.spd;
                        else if (dist < 7.5f) mv = -e.spd;
                        else
                        {
                            e.pos += new Vector3(-uz * e.strafe, 0, ux * e.strafe) * e.spd * 0.6f * dt;
                            if (Random.value < dt * 0.4f) e.strafe = -e.strafe;
                        }
                        if (e.cd <= 0 && dist < 24f) { e.st = ES.Aim; e.t = 0.55f; }
                    }
                }
            }

            e.pos += (new Vector3(ux, 0, uz) * mv + e.kb) * dt;
            e.kb *= Mathf.Pow(0.02f, dt);
            foreach (Enemy o in enemies)
            {
                if (o == e || o.dead || o.rise > 0) continue;
                float ox = e.pos.x - o.pos.x, oz = e.pos.z - o.pos.z, od = Mathf.Sqrt(ox * ox + oz * oz);
                float mn = 0.45f * (e.scale + o.scale) + 0.2f;
                if (od < mn && od > 1e-3f) { float push = (mn - od) * 0.5f; e.pos.x += ox / od * push; e.pos.z += oz / od * push; }
            }
            float pr2 = 0.45f + 0.4f * e.scale;
            if (dist < pr2) { e.pos.x -= ux * (pr2 - dist); e.pos.z -= uz * (pr2 - dist); }
            Collide(ref e.pos, 0.4f * e.scale);

            h.root.position = new Vector3(e.pos.x, 0, e.pos.z);
            h.root.rotation = Quaternion.Euler(0, e.face * Mathf.Rad2Deg, 0);
            bool moving = Mathf.Abs(mv) > 0.1f || e.st == ES.Charge;
            if (moving)
            {
                e.walk += dt * (e.st == ES.Charge ? 14f : Mathf.Abs(mv) * 2.6f) / e.scale * 1.6f;
                Mk.Walk(h, e.walk, 1f);
            }
            else Mk.Walk(h, e.walk, 0f);

            if (e.flash > 0) { e.flash -= dt; h.shirt.color = Color.Lerp(h.shirtBase, new Color(1f, 0.15f, 0.1f), 0.7f); }
            else h.shirt.color = h.shirtBase;

            if (e.bar != null)
            {
                bool show = e.hp < e.max;
                if (e.bar.gameObject.activeSelf != show) e.bar.gameObject.SetActive(show);
                if (show)
                {
                    e.bar.position = new Vector3(e.pos.x, 2.45f, e.pos.z);
                    e.bar.rotation = cam.transform.rotation;
                    e.barFill.localScale = new Vector3(0.9f * Mathf.Max(0, e.hp / e.max), 1, 1);
                }
            }
        }
    }

    float BossAI(Enemy e, float dt, float d, float ux, float uz)
    {
        Mk.Rig h = e.h;
        float mv = 0;
        if (pDead) return 0;
        if (!e.phase2 && e.hp < e.max * 0.5f) { e.phase2 = true; Banner("O Colosso está furioso", ""); sfx.Play(Sfx.Boom); shake = 0.4f; }
        float rate = e.phase2 ? 1.35f : 1f;
        switch (e.st)
        {
            case ES.Chase:
                FaceTo(e, dt, 3f);
                if (d > 3.6f) mv = e.spd * rate;
                h.armR.localEulerAngles = new Vector3(Mathf.Sin(e.walk) * 17f, 0, 0);
                h.armL.localEulerAngles = Vector3.zero;
                e.t -= dt;
                if (e.t <= 0)
                {
                    float r = Random.value;
                    if (d < 6.5f) Go(e, ES.SlamW, 1.0f);
                    else if (r < 0.45f) Go(e, ES.ChargeW, 0.75f);
                    else if (r < 0.75f || e.phase2) Go(e, ES.BurstW, 0.7f);
                    else Go(e, ES.SlamW, 1.0f);
                }
                break;
            case ES.SlamW:
                h.armR.localEulerAngles = new Vector3(-170f, 0, 0);
                if (e.tele == null) e.tele = Tele(true, e.pos, 5.2f, 0, out e.teleMat);
                e.teleMat.color = new Color(1f, 0.16f, 0.06f, 0.2f + 0.3f * Mathf.Abs(Mathf.Sin(e.t * 14f)));
                e.t -= dt;
                if (e.t <= 0)
                {
                    Destroy(e.tele.gameObject); e.tele = null;
                    h.armR.localEulerAngles = new Vector3(20f, 0, 0);
                    sfx.Play(Sfx.Boom); shake = 0.55f;
                    Sparks(new Vector3(e.pos.x + Mathf.Sin(e.face) * 2.5f, 0.3f, e.pos.z + Mathf.Cos(e.face) * 2.5f), 18, dustM, 7f);
                    if (d < 5.4f) HurtPlayer(e.dmg, new Vector3(ux, 0, uz));
                    Go(e, ES.Rec, 0.9f);
                }
                break;
            case ES.ChargeW:
                FaceTo(e, dt, 6f);
                h.armR.localEulerAngles = new Vector3(-90f, 0, 0);
                e.cdir = new Vector3(ux, 0, uz);
                if (e.tele == null) e.tele = Tele(false, e.pos, 3f, 22f, out e.teleMat);
                e.tele.position = new Vector3(e.pos.x, 0.06f, e.pos.z);
                e.tele.rotation = Quaternion.Euler(0, Mathf.Atan2(ux, uz) * Mathf.Rad2Deg, 0);
                e.teleMat.color = new Color(1f, 0.16f, 0.06f, 0.2f + 0.3f * Mathf.Abs(Mathf.Sin(e.t * 14f)));
                e.t -= dt;
                if (e.t <= 0) { Destroy(e.tele.gameObject); e.tele = null; e.hitDone = false; Go(e, ES.Charge, 0.95f); }
                break;
            case ES.Charge:
                e.pos += e.cdir * 18f * dt;
                e.face = Mathf.Atan2(e.cdir.x, e.cdir.z);
                if (!e.hitDone && new Vector2(pPos.x - e.pos.x, pPos.z - e.pos.z).magnitude < 2.4f) { e.hitDone = true; HurtPlayer(22f, e.cdir); }
                e.t -= dt;
                if (e.t <= 0 || new Vector2(e.pos.x, e.pos.z).magnitude > ARENA - 2f) { shake = 0.2f; Go(e, ES.Rec, 1.0f); }
                break;
            case ES.BurstW:
                h.armL.localEulerAngles = new Vector3(-160f, 0, 0);
                h.armR.localEulerAngles = new Vector3(-160f, 0, 0);
                e.t -= dt;
                if (e.t <= 0)
                {
                    int n = e.phase2 ? 18 : 14;
                    float off = R(0, 1);
                    for (int k = 0; k < n; k++)
                    {
                        float a = (k + off) / n * Mathf.PI * 2f;
                        ShootProj(new Vector3(e.pos.x, 1.6f, e.pos.z), new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), 8.5f, 14f, true);
                    }
                    sfx.Play(Sfx.Boom, 0.7f);
                    h.armL.localEulerAngles = Vector3.zero;
                    h.armR.localEulerAngles = Vector3.zero;
                    if (e.phase2 && !e.second) { e.second = true; Go(e, ES.BurstW, 0.45f); }
                    else { e.second = false; Go(e, ES.Rec, 0.8f); }
                }
                break;
            case ES.Rec:
                e.t -= dt;
                if (e.t <= 0) Go(e, ES.Chase, R(1.4f, 2.4f) / rate);
                break;
        }
        return mv;
    }

    static void Go(Enemy e, ES st, float t) { e.st = st; e.t = t; }

    void UpdateProjs(float dt)
    {
        for (int i = projs.Count - 1; i >= 0; i--)
        {
            Proj p = projs[i];
            p.t.position += p.v * dt;
            p.life -= dt;
            Vector3 pp = p.t.position;
            bool hit = false;
            if (new Vector2(pp.x - pPos.x, pp.z - pPos.z).magnitude < 0.65f && pp.y < 2.3f)
            {
                HurtPlayer(p.dmg, new Vector3(p.v.x, 0, p.v.z).normalized * 0.4f);
                hit = true;
            }
            if (!hit) foreach (Col c in cols) if (new Vector2(pp.x - c.x, pp.z - c.z).magnitude < c.r) { hit = true; break; }
            if (hit || p.life <= 0 || new Vector2(pp.x, pp.z).magnitude > ARENA + 3f)
            {
                if (hit) Sparks(pp, 4, sparkM, 5f);
                Destroy(p.t.gameObject);
                projs.RemoveAt(i);
            }
        }
    }

    void UpdatePicks(float dt)
    {
        float farm = 1f + 0.25f * save.b[2];
        for (int i = picks.Count - 1; i >= 0; i--)
        {
            Pick k = picks[i];
            k.age += dt;
            if (k.age < 0.5f)
            {
                k.v.y -= 18f * dt;
                k.pos += k.v * dt;
                if (k.pos.y < 0.5f) { k.pos.y = 0.5f; k.v.y *= -0.3f; k.v.x *= 0.6f; k.v.z *= 0.6f; }
            }
            else
            {
                k.pos.y = 0.6f + Mathf.Sin(k.age * 3f) * 0.12f;
                float dx = pPos.x - k.pos.x, dz = pPos.z - k.pos.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 4.5f && !pDead && d > 0.001f)
                {
                    float s = Mathf.Min(d, dt * (14f - d * 2f));
                    k.pos.x += dx / d * s; k.pos.z += dz / d * s;
                }
                if (d < 0.9f && !pDead)
                {
                    if (k.k == D.VIDA) hp = Mathf.Min(maxHp, hp + k.amt);
                    else run[k.k] += k.k == D.NUCLEO ? k.amt : Mathf.RoundToInt(k.amt * farm);
                    sfx.Play(Sfx.Pick, 0.6f);
                    Destroy(k.t.gameObject);
                    picks.RemoveAt(i);
                    continue;
                }
            }
            k.t.position = k.pos;
            k.t.Rotate(0, dt * 140f, 0, Space.World);
        }
    }

    void UpdateFx(float dt)
    {
        for (int i = fxs.Count - 1; i >= 0; i--)
        {
            Fx f = fxs[i];
            f.life -= dt;
            if (f.grav) { f.t.position += f.v * dt; f.v.y -= 16f * dt; }
            if (f.mat != null)
            {
                Color c = f.mat.color;
                c.a = Mathf.Max(0, f.life / f.max) * f.a0;
                f.mat.color = c;
            }
            if (f.life <= 0)
            {
                Destroy(f.t.gameObject);
                if (f.mat != null) Destroy(f.mat);
                fxs.RemoveAt(i);
            }
        }
        foreach (Transform f in fires) if (f != null) f.localScale = new Vector3(0.5f, 0.8f * R(0.85f, 1.15f), 0.5f);
    }

    void UpdateCam(float dt, Vector3 rgt)
    {
        float a = aimK, dist = 4.5f - 2.1f * a, sh = 0.8f + 0.1f * a;
        Vector3 f = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));
        Vector3 tgt = new Vector3(pPos.x, 1.75f, pPos.z) + rgt * sh;
        Vector3 cp = tgt - f * dist;
        if (cp.y < 0.35f) cp.y = 0.35f;
        if (shake > 0)
        {
            shake = Mathf.Max(0, shake - dt);
            float s = shake * 0.35f;
            cp += new Vector3(R(-s, s), R(-s, s), R(-s, s));
        }
        cam.transform.position = cp;
        cam.transform.rotation = Quaternion.LookRotation(f);
        cam.fieldOfView = Mathf.Lerp(60f, 45f, a);
    }
}
