using System;
using System.Collections.Generic;
using UnityEngine;

// Dados fixos do jogo: recursos, construções, fases e inimigos.
public static class D
{
    public const int MADEIRA = 0, METAL = 1, COMIDA = 2, NUCLEO = 3, VIDA = 4;
    public static readonly string[] ResName = { "Madeira", "Metal", "Comida", "Núcleo" };
    public static readonly Color[] ResColor = { Hex(0xb07a45), Hex(0x9aa6b2), Hex(0x7fbf5a), Hex(0xff4b3e) };

    public static Color Hex(int h, float a = 1f)
    {
        return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a);
    }

    public static string HexStr(Color c)
    {
        return ColorUtility.ToHtmlStringRGB(c);
    }

    public class BuildingDef
    {
        public string name, next, eff;
        public int[][] cost; // custo por nível: madeira, metal, comida, núcleo
    }

    public static readonly BuildingDef[] Buildings =
    {
        new BuildingDef { name = "Ferraria", next = "+25% de dano", eff = "Dano das armas +{0}%",
            cost = new[] { new[] { 30, 20, 0, 0 }, new[] { 60, 50, 0, 0 }, new[] { 90, 90, 0, 1 } } },
        new BuildingDef { name = "Muralha", next = "+25 de vida", eff = "Vida máxima +{0}",
            cost = new[] { new[] { 40, 10, 0, 0 }, new[] { 70, 40, 20, 0 }, new[] { 100, 80, 40, 1 } } },
        new BuildingDef { name = "Fazenda", next = "+25% de recursos", eff = "Recursos coletados +{0}%",
            cost = new[] { new[] { 25, 0, 15, 0 }, new[] { 50, 20, 35, 0 }, new[] { 80, 50, 60, 0 } } },
    };

    public const int DECO_FOREST = 0, DECO_RUINS = 1, DECO_FORT = 2;

    public class PhaseDef
    {
        public string name, desc;
        public int deco, waves;
        public Color ground, sky, sun;
        public float sunI, mul;
        public bool boss;
        public int[] bonus;
    }

    public static readonly PhaseDef[] Phases =
    {
        new PhaseDef { name = "Mata Queimada", desc = "Saqueadores tomaram a mata. Limpe a área.", deco = DECO_FOREST,
            ground = Hex(0x56602f), sky = Hex(0xa8bfc6), sun = Hex(0xfff0d0), sunI = 1.25f, waves = 3, mul = 1f,
            bonus = new[] { 15, 12, 10, 0 } },
        new PhaseDef { name = "Ruínas da Estrada", desc = "Atiradores escondidos entre as ruínas.", deco = DECO_RUINS,
            ground = Hex(0x75695a), sky = Hex(0xcdb894), sun = Hex(0xffe0b0), sunI = 1.2f, waves = 3, mul = 1.25f,
            bonus = new[] { 25, 25, 15, 0 } },
        new PhaseDef { name = "Fortaleza do Colosso", desc = "O Colosso guarda o núcleo da fortaleza.", deco = DECO_FORT,
            ground = Hex(0x3b3534), sky = Hex(0x40302c), sun = Hex(0xffb080), sunI = 0.9f, waves = 2, mul = 1.5f, boss = true,
            bonus = new[] { 40, 40, 25, 0 } },
    };

    public class EnemyDef
    {
        public float hp, spd, dmg, range, cd;
        public Color shirt, pants;
        public int[] dropMin, dropMax; // por recurso
    }

    public const int RAIDER = 0, GUNNER = 1;
    public static readonly EnemyDef[] Enemies =
    {
        new EnemyDef { hp = 45, spd = 3.5f, dmg = 10, range = 1.7f, cd = 1.1f, shirt = Hex(0x7a2a22), pants = Hex(0x2b2522),
            dropMin = new[] { 2, 0, 0, 0 }, dropMax = new[] { 4, 0, 0, 0 } },
        new EnemyDef { hp = 32, spd = 2.7f, dmg = 8, range = 12f, cd = 1.9f, shirt = Hex(0x4f5a2c), pants = Hex(0x2e2a22),
            dropMin = new[] { 0, 2, 0, 0 }, dropMax = new[] { 2, 4, 0, 0 } },
    };
}

[Serializable]
public class SaveData
{
    public int[] res = new int[4];
    public int[] b = new int[3];
    public int unlocked = 1;
    public List<int> cleared = new List<int>();

    const string KEY = "ultimo-bastiao-v1";

    public static SaveData Load()
    {
        try
        {
            string s = PlayerPrefs.GetString(KEY, "");
            if (!string.IsNullOrEmpty(s))
            {
                SaveData d = JsonUtility.FromJson<SaveData>(s);
                if (d != null)
                {
                    if (d.res == null || d.res.Length < 4) d.res = new int[4];
                    if (d.b == null || d.b.Length < 3) d.b = new int[3];
                    if (d.cleared == null) d.cleared = new List<int>();
                    if (d.unlocked < 1) d.unlocked = 1;
                    return d;
                }
            }
        }
        catch (Exception) { }
        return new SaveData();
    }

    public void Save()
    {
        PlayerPrefs.SetString(KEY, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(KEY);
        PlayerPrefs.Save();
    }
}
