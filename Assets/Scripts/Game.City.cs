using System.Collections.Generic;
using UnityEngine;

// A vila: construções que evoluem com os recursos.
public partial class Game
{
    class Villager { public Mk.Rig h; public Vector3 tgt; public float wait, walk; }
    readonly List<Villager> villagers = new List<Villager>();
    float cityAng;
    const float PANEL_W = 560f; // largura do painel (em unidades virtuais)

    void GoCity()
    {
        ClearLevel();
        lvlRoot.gameObject.SetActive(false);
        cityRoot.gameObject.SetActive(true);
        pr.root.gameObject.SetActive(false);
        flashL.intensity = 0f;
        Time.timeScale = 1f;
        state = St.City;
        showHelp = false;
        cityTab = 0;
        FreeCursor();
        BuildCity();
        Resources.UnloadUnusedAssets();
    }

    Transform House(float x, float z, float s, float rotDeg, int wall, int roof)
    {
        Transform g = Mk.Empty(cityRoot, new Vector3(x, 0, z));
        g.localRotation = Quaternion.Euler(0, rotDeg, 0);
        Mk.Part(Mk.Cube, Mk.Mat(D.Hex(wall)), g, new Vector3(0, 1f * s, 0), new Vector3(2.6f * s, 2f * s, 2.2f * s));
        Transform r = Mk.Part(Mk.Cone4, Mk.Mat(D.Hex(roof)), g, new Vector3(0, 2.6f * s, 0), new Vector3(3.7f * s, 1.4f * s, 3.3f * s));
        r.localRotation = Quaternion.Euler(0, 45, 0);
        Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0x3a2a1c)), g, new Vector3(0, 0.6f * s, 1.11f * s), new Vector3(0.6f * s, 1.2f * s, 0.05f));
        return g;
    }

    void Stakes(float x, float z, float w, float d)
    {
        Material m = Mk.Mat(D.Hex(0x8a6a44));
        for (int i = 0; i < 4; i++)
        {
            float sx = (i % 2 == 0 ? -1 : 1) * w / 2f, sz = (i < 2 ? -1 : 1) * d / 2f;
            Mk.Part(Mk.Cylinder, m, cityRoot, new Vector3(x + sx, 0.5f, z + sz), new Vector3(0.12f, 1f, 0.12f));
        }
        Mk.Part(Mk.Cube, Mk.Unlit(new Color(1, 1, 1, 0.12f)), cityRoot, new Vector3(x, 1.2f, z), new Vector3(w, 2.4f, d), false);
    }

    void BuildCity()
    {
        ClearChildren(cityRoot);
        villagers.Clear();
        int[] b = save.b;
        int tot = b[0] + b[1] + b[2];
        SetAtmosphere(D.Hex(0xb3c6cf), D.Hex(0x5d6a36), D.Hex(0xffe8c8), 1.25f, 40f, 130f, new Vector3(45, 30, 0));
        Mk.Ground(cityRoot, D.Hex(0x5d6a36), 220, 44);
        Transform dirt = Mk.Part(Mk.Disc, Mk.Mat(D.Hex(0x7a6448), 0.05f), cityRoot, new Vector3(0, 0.02f, 0), new Vector3(11, 1, 11), false);
        dirt.name = "dirt";

        // fogueira
        Mk.Part(Mk.Cylinder, Mk.Mat(D.Hex(0x5a5048)), cityRoot, new Vector3(0, 0.15f, 0), new Vector3(1.6f, 0.3f, 1.6f));
        fires.Clear();
        fires.Add(Mk.Part(Mk.Cone, Mk.Emis(D.Hex(0xff7a2f), D.Hex(0xff5a10) * 2.5f), cityRoot, new Vector3(0, 0.7f, 0), new Vector3(0.9f, 1.1f, 0.9f), false));
        fireL.transform.position = new Vector3(0, 1.5f, 0);
        fireL.intensity = 1.6f;

        // casas
        int nh = 4 + tot;
        int[] walls = { 0x8d7a5f, 0x9a8566, 0x7f6e57 }, roofs = { 0x5a3a28, 0x6b4430, 0x4f3322 };
        for (int k = 0; k < nh; k++)
        {
            float a = k / (float)nh * Mathf.PI * 2f + 0.4f;
            float x = Mathf.Cos(a) * 9.5f, z = Mathf.Sin(a) * 9.5f;
            if (Mathf.Abs(x + 7f) < 4f && Mathf.Abs(z + 4f) < 4f) continue;
            if (Mathf.Abs(x - 7f) < 4f && Mathf.Abs(z - 4f) < 4f) continue;
            float rot = Mathf.Atan2(-x, -z) * Mathf.Rad2Deg; // porta virada pro centro
            House(x, z, R(0.8f, 1f), rot, walls[k % 3], roofs[k % 3]);
        }

        // ferraria
        if (b[0] > 0)
        {
            float s = 0.9f + 0.15f * b[0];
            Transform g = House(-7, -4, s * 1.2f, 35, 0x6d6a66, 0x3a3330);
            Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0x4a4440)), g, new Vector3(0.9f * s, 3.4f * s, -0.4f * s), new Vector3(0.6f * s, 2f * s, 0.6f * s));
            Mk.Part(Mk.Cube, Mk.Emis(D.Hex(0xff6a20), D.Hex(0xff4a10) * 2f), g, new Vector3(0.9f * s, 4.45f * s, -0.4f * s), new Vector3(0.45f * s, 0.1f, 0.45f * s), false);
            Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0x2b2b2b), 0.6f, 0.8f), g, new Vector3(1.8f * s, 0.45f, 1.6f * s), new Vector3(0.8f, 0.5f, 0.4f));
            if (b[0] >= 3) Mk.Part(Mk.Cube, Mk.Mat(D.Hex(0xb02a20)), g, new Vector3(-1.4f * s, 2.6f * s, 1.15f * s), new Vector3(0.5f, 1.4f, 0.04f));
        }
        else Stakes(-7, -4, 3.6f, 3f);

        // fazenda
        if (b[2] > 0)
        {
            for (int k = 0; k < b[2] * 2; k++)
            {
                float fx = 6f + (k % 2) * 3.4f, fz = 3f + (k / 2) * 2.6f;
                Mk.Part(Mk.Cube, Mk.Mat(D.Hex(k % 3 == 2 ? 0xc9b04a : 0x6f9a3a), 0.05f), cityRoot, new Vector3(fx, 0.12f, fz), new Vector3(3f, 0.24f, 2.2f));
            }
            if (b[2] >= 2) House(11.5f, 5f, 1.1f, -70, 0x8a3a2a, 0x4a2a20);
        }
        else Stakes(7, 4, 3.6f, 3f);

        // muralha
        if (b[1] > 0)
        {
            int n = 72;
            float hgt = 1.8f + 0.6f * b[1];
            bool stone = b[1] >= 3;
            Material wm = Mk.Mat(D.Hex(stone ? 0x8a8580 : 0x7a5634));
            for (int k = 0; k < n; k++)
            {
                float a = k / (float)n * Mathf.PI * 2f;
                float gate = Mathf.Abs(Mathf.Repeat(a - Mathf.PI / 2f + Mathf.PI, Mathf.PI * 2f) - Mathf.PI);
                if (gate < 0.12f) continue;
                Vector3 p = new Vector3(Mathf.Cos(a) * 16f, hgt / 2f, Mathf.Sin(a) * 16f);
                Transform t = Mk.Part(stone ? Mk.Cube : Mk.Cylinder, wm, cityRoot, p, stone ? new Vector3(1.5f, hgt, 0.8f) : new Vector3(0.5f, hgt, 0.5f));
                t.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 0);
            }
            if (b[1] >= 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = Mathf.PI / 2f + s * 0.16f;
                    Mk.Part(Mk.Cube, wm, cityRoot, new Vector3(Mathf.Cos(a) * 16f, hgt * 0.75f, Mathf.Sin(a) * 16f), new Vector3(1.6f, hgt * 1.5f, 1.6f));
                }
        }

        // moradores
        int[] shirts = { 0x8a5a3a, 0x4a6a8a, 0x7a7a4a, 0x8a4a5a };
        int nv = 3 + tot;
        for (int k = 0; k < nv; k++)
        {
            Mk.Rig h = Mk.Human(D.Hex(shirts[k % 4]), D.Hex(0x3a342c), D.Hex(0xc49a7a), 0.72f, cityRoot);
            float a = R(0, 6.28f), r = R(2.5f, 7f);
            h.root.position = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            villagers.Add(new Villager { h = h, wait = R(0, 2) });
        }
    }

    void UpdateCity(float dt)
    {
        cityAng += dt * 0.07f;
        float r = 27f;
        cam.transform.position = new Vector3(Mathf.Cos(cityAng) * r, 15f, Mathf.Sin(cityAng) * r);
        cam.transform.LookAt(Vector3.zero);
        cam.fieldOfView = 55f;
        float panelPx = PANEL_W * InputHub.S;
        float frac = Mathf.Clamp01(1f - panelPx / Screen.width);
        cam.rect = new Rect(0, 0, Mathf.Max(0.2f, frac), 1);

        fireL.intensity = 1.4f + Random.value * 0.5f;
        foreach (Transform f in fires) if (f != null) f.localScale = new Vector3(0.9f, 1.1f * R(0.9f, 1.2f), 0.9f);

        foreach (Villager v in villagers)
        {
            Vector3 p = v.h.root.position;
            if (v.wait > 0)
            {
                v.wait -= dt;
                Mk.Walk(v.h, v.walk, 0);
                if (v.wait <= 0)
                {
                    float a = R(0, 6.28f), rr = R(2.5f, 8f);
                    v.tgt = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                }
                continue;
            }
            float dx = v.tgt.x - p.x, dz = v.tgt.z - p.z, d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d < 0.2f) { v.wait = R(1, 4); continue; }
            p.x += dx / d * 1.4f * dt;
            p.z += dz / d * 1.4f * dt;
            v.h.root.position = p;
            v.h.root.rotation = Quaternion.Euler(0, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, 0);
            v.walk += dt * 7f;
            Mk.Walk(v.h, v.walk, 1);
        }
    }

    bool Afford(int[] c)
    {
        for (int k = 0; k < 4; k++) if (save.res[k] < c[k]) return false;
        return true;
    }

    void Upgrade(int k)
    {
        int lvl = save.b[k];
        if (lvl >= 3) return;
        int[] c = D.Buildings[k].cost[lvl];
        if (!Afford(c)) return;
        for (int i = 0; i < 4; i++) save.res[i] -= c[i];
        save.b[k]++;
        save.Save();
        sfx.Play(Sfx.Win, 0.6f);
        BuildCity();
    }
}
