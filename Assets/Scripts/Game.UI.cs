using UnityEngine;

// Interface desenhada por código (IMGUI): vila, HUD, pausa, resultado, ajuda e botões de toque.
// Coordenadas "virtuais": altura sempre 720, largura proporcional à tela.
public partial class Game
{
    bool showHelp, resetArm, showFocus, submitReq;
    int cityTab, navCount, lastNav, focus;
    float resetArmT;
    string screenKey = "";
    int[] resGain = new int[4];
    string resTitle = "", resSub = "";
    string banT = "", banS = "";
    float banTime = -10f, hintUntil;

    GUIStyle stTitle, stH, stTxt, stMut, stMutR, stBtn, stPri, stBig, stSub, stHud, stAmmo, stTouch, stCenter;
    float styleS = -1f;
    Texture2D tWhite, tCircle, tVignette;

    static readonly Color ACC = new Color(1f, 0.478f, 0.184f);
    static readonly Color PANEL = new Color(0.055f, 0.067f, 0.075f, 1f);
    static readonly Color CARD = new Color(0.1f, 0.115f, 0.125f, 1f);

    void Banner(string t, string s) { banT = t; banS = s; banTime = Time.unscaledTime; }
    void ShowHint() { hintUntil = Time.unscaledTime + 7f; }

    // ---------- navegação de menu (controle e teclado) ----------
    void MenuInput()
    {
        if (state == St.Play) return;
        string key = state + "/" + showHelp + "/" + cityTab;
        if (key != screenKey) { screenKey = key; focus = 0; }
        if (inp.dev == InputHub.Dev.Touch) showFocus = false;
        if (inp.navV != 0 || inp.navH != 0)
        {
            if (lastNav > 0) focus = ((focus + inp.navV + inp.navH) % lastNav + lastNav) % lastNav;
            showFocus = true;
            sfx.Play(Sfx.Ui, 0.4f);
        }
        if (inp.submit) { submitReq = true; showFocus = true; }
        if (showHelp && inp.back) { showHelp = false; return; }
        if (state == St.Pause && !showHelp && (inp.back || inp.pause)) Resume();
    }

    // ---------- utilidades ----------
    static float S { get { return InputHub.S; } }
    static Rect Px(Rect r) { float s = S; return new Rect(r.x * s, r.y * s, r.width * s, r.height * s); }

    Texture2D Solid(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        t.hideFlags = HideFlags.DontSave;
        return t;
    }

    Texture2D Radial(int n, bool vignette)
    {
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float c = (n - 1) / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = vignette ? Mathf.Clamp01((d - 0.55f) / 0.6f) : Mathf.Clamp01((1f - d) * n * 0.5f);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        t.wrapMode = TextureWrapMode.Clamp;
        t.Apply();
        t.hideFlags = HideFlags.DontSave;
        return t;
    }

    GUIStyle Style(int size, Color col, FontStyle fs = FontStyle.Normal, TextAnchor al = TextAnchor.UpperLeft, bool wrap = false)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * S));
        s.normal.textColor = col;
        s.fontStyle = fs;
        s.alignment = al;
        s.wordWrap = wrap;
        s.richText = true;
        s.padding = new RectOffset(0, 0, 0, 0);
        s.margin = new RectOffset(0, 0, 0, 0);
        return s;
    }

    GUIStyle ButtonStyle(Color n, Color h, Color a, Color txt)
    {
        GUIStyle s = new GUIStyle(GUI.skin.button);
        s.fontSize = Mathf.RoundToInt(21 * S);
        s.fontStyle = FontStyle.Bold;
        s.alignment = TextAnchor.MiddleCenter;
        s.normal.background = Solid(n); s.normal.textColor = txt;
        s.hover.background = Solid(h); s.hover.textColor = txt;
        s.active.background = Solid(a); s.active.textColor = txt;
        s.focused.background = Solid(n); s.focused.textColor = txt;
        s.onNormal.background = Solid(n); s.onNormal.textColor = txt;
        s.border = new RectOffset(0, 0, 0, 0);
        s.padding = new RectOffset(6, 6, 4, 4);
        s.wordWrap = true;
        return s;
    }

    void InitStyles()
    {
        if (tWhite == null) { tWhite = Solid(Color.white); tCircle = Radial(128, false); tVignette = Radial(128, true); }
        if (Mathf.Abs(styleS - S) < 0.001f && stTxt != null) return;
        styleS = S;
        Color ink = new Color(0.925f, 0.9f, 0.855f), mut = new Color(0.64f, 0.615f, 0.573f);
        stTitle = Style(48, ACC, FontStyle.Bold);
        stH = Style(26, ink, FontStyle.Bold);
        stTxt = Style(21, ink, FontStyle.Normal, TextAnchor.UpperLeft, true);
        stMut = Style(18, mut, FontStyle.Normal, TextAnchor.UpperLeft, true);
        stMutR = Style(18, new Color(0.85f, 0.85f, 0.85f), FontStyle.Normal, TextAnchor.UpperRight);
        stBig = Style(60, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        stSub = Style(22, ACC, FontStyle.Bold, TextAnchor.MiddleCenter);
        stHud = Style(26, Color.white, FontStyle.Bold);
        stAmmo = Style(52, Color.white, FontStyle.Bold, TextAnchor.UpperRight);
        stTouch = Style(15, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        stCenter = Style(21, ink, FontStyle.Bold, TextAnchor.MiddleCenter, true);
        stBtn = ButtonStyle(new Color(0.15f, 0.17f, 0.185f), new Color(0.2f, 0.22f, 0.25f), new Color(0.24f, 0.27f, 0.29f), ink);
        stPri = ButtonStyle(ACC, new Color(1f, 0.56f, 0.31f), new Color(0.91f, 0.42f, 0.13f), new Color(0.11f, 0.055f, 0.016f));
    }

    void Fill(Rect vr, Color c)
    {
        Color oc = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, c.a * oc.a);
        GUI.DrawTexture(Px(vr), tWhite);
        GUI.color = oc;
    }

    void Outline(Rect vr, float t, Color c)
    {
        Fill(new Rect(vr.x - t, vr.y - t, vr.width + 2 * t, t), c);
        Fill(new Rect(vr.x - t, vr.yMax, vr.width + 2 * t, t), c);
        Fill(new Rect(vr.x - t, vr.y, t, vr.height), c);
        Fill(new Rect(vr.xMax, vr.y, t, vr.height), c);
    }

    void Circle(float x, float y, float r, Color c)
    {
        Color oc = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(Px(new Rect(x - r, y - r, r * 2, r * 2)), tCircle);
        GUI.color = oc;
    }

    void L(Rect vr, string text, GUIStyle st) { GUI.Label(Px(vr), text, st); }

    void Sh(Rect vr, string text, GUIStyle st)
    {
        Color oc = GUI.color;
        GUI.color = new Color(0, 0, 0, 0.75f * oc.a);
        GUI.Label(Px(new Rect(vr.x + 2, vr.y + 2, vr.width, vr.height)), StripColor(text), st);
        GUI.color = oc;
        GUI.Label(Px(vr), text, st);
    }

    static string StripColor(string s)
    {
        return System.Text.RegularExpressions.Regex.Replace(s, "<color=[^>]*>|</color>", "");
    }

    void Btn(Rect vr, string label, bool enabled, bool primary, System.Action act)
    {
        Rect r = Px(vr);
        int nav = -1;
        if (enabled) nav = navCount++;
        Color oc = GUI.color;
        bool oe = GUI.enabled;
        if (!enabled) { GUI.enabled = false; GUI.color = new Color(1, 1, 1, 0.45f); }
        bool clicked = GUI.Button(r, label, primary ? stPri : stBtn);
        GUI.enabled = oe;
        GUI.color = oc;
        if (enabled && showFocus && nav == focus) Outline(vr, 3f, Color.white);
        if (enabled && clicked) { pending = act; sfx.Play(Sfx.Ui, 0.5f); }
        if (enabled && submitReq && nav == focus && Event.current.type == EventType.Repaint)
        {
            submitReq = false;
            pending = act;
            sfx.Play(Sfx.Ui, 0.5f);
        }
    }

    // ---------- desenho ----------
    void OnGUI()
    {
        InitStyles();
        navCount = 0;
        if (showHelp) DrawHelp();
        else
        {
            switch (state)
            {
                case St.City: DrawCity(); break;
                case St.Play: DrawHud(); break;
                case St.Pause: DrawHud(); DrawPause(); break;
                case St.Result: DrawResult(); break;
            }
        }
        if (Event.current.type == EventType.Repaint)
        {
            lastNav = navCount;
            submitReq = false;
        }
    }

    void DrawCity()
    {
        float vw = InputHub.VW, x0 = vw - PANEL_W;
        Fill(new Rect(x0, 0, PANEL_W, 720), PANEL);
        Fill(new Rect(x0, 0, 2, 720), new Color(1, 1, 1, 0.08f));
        float x = x0 + 26, w = PANEL_W - 52, y = 18;
        L(new Rect(x, y, w, 60), "Último Bastião", stTitle); y += 60;
        L(new Rect(x, y, w, 28), "Protótipo na Unity · gráficos simples por enquanto", stMut); y += 36;
        float cw = w / 4f;
        for (int k = 0; k < 4; k++)
        {
            Fill(new Rect(x + k * cw, y + 6, 13, 13), D.ResColor[k]);
            L(new Rect(x + k * cw + 19, y, cw - 19, 28), D.ResName[k] + " <b>" + save.res[k] + "</b>", stMut);
        }
        y += 44;
        Btn(new Rect(x, y, w / 2 - 6, 48), "Missões", true, cityTab == 0, () => cityTab = 0);
        Btn(new Rect(x + w / 2 + 6, y, w / 2 - 6, 48), "Vila", true, cityTab == 1, () => cityTab = 1);
        y += 62;
        if (cityTab == 0)
        {
            for (int i = 0; i < D.Phases.Length; i++)
            {
                D.PhaseDef ph = D.Phases[i];
                bool locked = i + 1 > save.unlocked, done = save.cleared.Contains(i);
                Fill(new Rect(x, y, w, 128), CARD);
                L(new Rect(x + 16, y + 12, w - 200, 34), (i + 1) + ". " + ph.name, stH);
                L(new Rect(x + 16, y + 50, w - 210, 72), locked ? "Termine a missão anterior para liberar." : ph.desc + (done ? "  · Concluída" : ""), stMut);
                int idx = i;
                Btn(new Rect(x + w - 176, y + 37, 160, 54), locked ? "Bloqueada" : done ? "Jogar de novo" : "Jogar", !locked, !locked, () => StartPhase(idx));
                y += 138;
            }
        }
        else
        {
            for (int k = 0; k < 3; k++)
            {
                D.BuildingDef bd = D.Buildings[k];
                int lvl = save.b[k];
                bool max = lvl >= 3;
                int[] cost = max ? null : bd.cost[lvl];
                Fill(new Rect(x, y, w, 128), CARD);
                L(new Rect(x + 16, y + 10, w - 200, 34), bd.name + "  <color=#ff7a2f>nível " + lvl + "/3</color>", stH);
                L(new Rect(x + 16, y + 46, w - 200, 28), lvl > 0 ? string.Format(bd.eff, 25 * lvl) : "Ainda não construída", stMut);
                L(new Rect(x + 16, y + 74, w - 200, 52), max ? "Nível máximo" : bd.next + ": " + CostStr(cost), stMut);
                int kk = k;
                Btn(new Rect(x + w - 176, y + 37, 160, 54), max ? "Máximo" : lvl > 0 ? "Melhorar" : "Construir", !max && Afford(cost), false, () => Upgrade(kk));
                y += 138;
            }
        }
        if (resetArm && Time.unscaledTime - resetArmT > 3f) resetArm = false;
        Btn(new Rect(x, 652, w / 2 - 6, 50), "Controles", true, false, () => showHelp = true);
        Btn(new Rect(x + w / 2 + 6, 652, w / 2 - 6, 50), resetArm ? "Confirmar?" : "Recomeçar", true, false, () =>
        {
            if (!resetArm) { resetArm = true; resetArmT = Time.unscaledTime; return; }
            resetArm = false;
            SaveData.Reset();
            save = new SaveData();
            save.Save();
            BuildCity();
        });
    }

    string CostStr(int[] c)
    {
        string s = "";
        for (int k = 0; k < 4; k++)
        {
            if (c[k] <= 0) continue;
            if (s.Length > 0) s += " · ";
            string part = c[k] + " " + D.ResName[k].ToLower();
            s += save.res[k] >= c[k] ? part : "<color=#ff8a7a>" + part + "</color>";
        }
        return s;
    }

    string HintText()
    {
        switch (inp.dev)
        {
            case InputHub.Dev.Pad: return "Analógico esq.: mover · dir.: câmera · RT atira · LT mira · X espada · A esquiva · Y recarrega";
            case InputHub.Dev.Touch: return "Esquerda: mover · arraste à direita: câmera · botões para tiro, espada, esquiva e mira";
            default: return "WASD move · mouse gira a câmera · clique atira · botão direito mira · F espada · Espaço esquiva · R recarrega";
        }
    }

    void DrawHud()
    {
        float vw = InputHub.VW;
        bool touch = inp.dev == InputHub.Dev.Touch;

        float ho = pDead ? 0.8f : hurtT * 1.4f;
        if (ho > 0)
        {
            Color oc = GUI.color;
            GUI.color = new Color(0.8f, 0.08f, 0.04f, Mathf.Clamp01(ho));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tVignette);
            GUI.color = oc;
        }

        Sh(new Rect(24, 14, 700, 36), (phaseIdx + 1) + ". " + P.name, stHud);
        Sh(new Rect(24, 50, 400, 30), (ls == LS.Boss || ls == LS.BossDead) ? "Chefe" : "Onda " + Mathf.Max(1, wave) + "/" + P.waves, stTxt);
        float rx = 24;
        for (int k = 0; k < 4; k++)
        {
            if (k == D.NUCLEO && run[k] == 0) continue;
            Fill(new Rect(rx, 90, 14, 14), D.ResColor[k]);
            Sh(new Rect(rx + 20, 83, 80, 30), run[k].ToString(), stTxt);
            rx += 90;
        }

        if (bossE != null && !bossE.dead && bossE.rise <= 0)
        {
            float bw = Mathf.Min(560f, vw * 0.55f), bx = (vw - bw) / 2f;
            Sh(new Rect(bx, 14, bw, 30), "O COLOSSO", stCenter);
            Fill(new Rect(bx, 48, bw, 14), new Color(0, 0, 0, 0.6f));
            Fill(new Rect(bx + 2, 50, (bw - 4) * Mathf.Clamp01(bossE.hp / bossE.max), 10), new Color(0.78f, 0.13f, 0.1f));
        }

        float cx = vw / 2f, cy = 360f;
        Color cc = hitT > 0 ? new Color(1f, 0.35f, 0.24f) : Color.white;
        cc.a = touch && aimK < 0.2f ? 0.5f : 0.9f;
        Fill(new Rect(cx - 1, cy - 11, 2, 22), cc);
        Fill(new Rect(cx - 11, cy - 1, 22, 2), cc);

        Sh(new Rect(24, 642, 400, 28), "Vida " + Mathf.CeilToInt(hp) + "/" + Mathf.RoundToInt(maxHp), stTxt);
        Fill(new Rect(24, 676, 320, 16), new Color(0, 0, 0, 0.55f));
        Fill(new Rect(26, 678, 316 * Mathf.Clamp01(hp / maxHp), 12), ACC);

        float ax = vw - 230, ay = touch ? 96 : 600;
        Sh(new Rect(ax, ay, 206, 60), reloadT > 0 ? "..." : ammo.ToString(), stAmmo);
        Sh(new Rect(ax, ay + 58, 206, 26), reloadT > 0 ? "recarregando" : "de " + MAG + " no pente", stMutR);
        Fill(new Rect(vw - 24 - 60, ay + 88, 60, 6), new Color(1, 1, 1, dodgeCD > 0 ? 0.3f : 1f));

        float bt = Time.unscaledTime - banTime;
        if (bt < 2.2f)
        {
            float a = bt < 0.25f ? bt / 0.25f : bt > 1.65f ? (2.2f - bt) / 0.55f : 1f;
            Color oc = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            Sh(new Rect(0, 190, vw, 80), banT, stBig);
            if (!string.IsNullOrEmpty(banS)) Sh(new Rect(0, 272, vw, 34), banS, stSub);
            GUI.color = oc;
        }

        if (Time.unscaledTime < hintUntil)
        {
            float hw = Mathf.Min(vw - 40, 1000), hy = touch ? 130 : 588;
            Fill(new Rect((vw - hw) / 2f, hy, hw, 40), new Color(0, 0, 0, 0.6f));
            L(new Rect((vw - hw) / 2f, hy, hw, 40), HintText(), stCenter);
        }

        if (touch && state == St.Play) DrawTouch();
    }

    void DrawTouch()
    {
        if (inp.moveFinger >= 0)
        {
            Circle(inp.joyOrigin.x, inp.joyOrigin.y, 66, new Color(1, 1, 1, 0.18f));
            Vector2 d = inp.joyPos - inp.joyOrigin;
            if (d.magnitude > 60f) d = d.normalized * 60f;
            Circle(inp.joyOrigin.x + d.x, inp.joyOrigin.y + d.y, 26, new Color(1, 1, 1, 0.5f));
        }
        Vector3[] bs = InputHub.TouchButtons();
        for (int i = 0; i < bs.Length; i++)
        {
            bool on = inp.TouchHeld(i + 1) || (i == 3 && inp.touchAimToggle);
            Circle(bs[i].x, bs[i].y, bs[i].z + 2, new Color(1, 1, 1, 0.35f));
            Circle(bs[i].x, bs[i].y, bs[i].z - 1, on ? new Color(1f, 0.48f, 0.18f, 0.8f) : new Color(0.08f, 0.08f, 0.08f, 0.55f));
            L(new Rect(bs[i].x - bs[i].z, bs[i].y - 14, bs[i].z * 2, 28), InputHub.TouchLabels[i], stTouch);
        }
    }

    Rect ModalBox(float w, float h)
    {
        float vw = InputHub.VW;
        Fill(new Rect(0, 0, vw, 720), new Color(0.02f, 0.03f, 0.035f, 0.62f));
        Rect r = new Rect((vw - w) / 2f, (720 - h) / 2f, w, h);
        Fill(r, new Color(0.082f, 0.098f, 0.11f, 1f));
        Outline(r, 1f, new Color(1, 1, 1, 0.12f));
        return r;
    }

    void DrawPause()
    {
        Rect r = ModalBox(640, 300);
        float x = r.x + 30, w = r.width - 60;
        L(new Rect(x, r.y + 24, w, 56), "Pausado", stTitle);
        float bw = (w - 24) / 3f, by = r.y + 110;
        Btn(new Rect(x, by, bw, 56), "Continuar", true, true, Resume);
        Btn(new Rect(x + bw + 12, by, bw, 56), "Controles", true, false, () => showHelp = true);
        Btn(new Rect(x + 2 * (bw + 12), by, bw, 56), "Abandonar", true, false, Abandon);
        L(new Rect(x, by + 80, w, 50), "Ao abandonar, você leva metade do que coletou.", stMut);
    }

    void DrawResult()
    {
        Rect r = ModalBox(660, 340);
        float x = r.x + 30, w = r.width - 60;
        L(new Rect(x, r.y + 24, w, 56), resTitle, stTitle);
        L(new Rect(x, r.y + 84, w, 54), resSub, stMut);
        float gx = x;
        bool any = false;
        for (int k = 0; k < 4; k++)
        {
            if (resGain[k] <= 0) continue;
            any = true;
            Fill(new Rect(gx, r.y + 158, 14, 14), D.ResColor[k]);
            L(new Rect(gx + 20, r.y + 150, 140, 30), D.ResName[k] + " <b>+" + resGain[k] + "</b>", stTxt);
            gx += 150;
        }
        if (!any) L(new Rect(x, r.y + 150, w, 30), "Nada coletado desta vez.", stMut);
        Btn(new Rect(x, r.y + 230, 300, 60), "Voltar para a vila", true, true, GoCity);
    }

    void DrawHelp()
    {
        float vw = InputHub.VW;
        float w = Mathf.Min(980f, vw - 40f);
        Rect r = ModalBox(w, 560);
        float x = r.x + 30, iw = r.width - 60;
        L(new Rect(x, r.y + 22, iw, 56), "Controles", stTitle);
        float cw = (iw - 40) / 3f, cy = r.y + 96;
        string[] heads = { "Controle (8BitDo)", "Teclado e mouse", "Toque" };
        string[] bodies =
        {
            "Analógico esq.: mover\nAnalógico dir.: câmera\nRT: atirar · LT: mirar\nX ou RB: espada (combo de 3)\nA ou B: esquiva\nY: recarregar\nStart: pausa\nMenus: direcional + A",
            "WASD: mover\nMouse: câmera\nClique esq.: atirar\nClique dir.: mirar\nF: espada · Espaço: esquiva\nR: recarregar · Esc: pausa\nSem mouse: setas giram\na câmera e K atira",
            "Lado esquerdo: mover\nArrastar à direita: câmera\nBotões na tela: tiro,\nespada, esquiva e mira\nII: pausa"
        };
        for (int i = 0; i < 3; i++)
        {
            float cx = x + i * (cw + 20);
            L(new Rect(cx, cy, cw, 32), "<color=#ff7a2f>" + heads[i] + "</color>", stH);
            L(new Rect(cx, cy + 40, cw, 300), bodies[i], stMut);
        }
        Btn(new Rect(x, r.yMax - 84, 220, 56), "Fechar", true, true, () => showHelp = false);
    }
}
