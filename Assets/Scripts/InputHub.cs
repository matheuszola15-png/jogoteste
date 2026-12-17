using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using ETouchPhase = UnityEngine.InputSystem.TouchPhase;
#endif

// Junta teclado+mouse, controle (8BitDo/Xbox/PS) e toque numa entrada só.
public class InputHub
{
    public enum Dev { Kb, Pad, Touch }
    public Dev dev = Dev.Kb;

    // jogo
    public Vector2 move, stickLook, lookDelta;
    public bool shoot, aim, melee, dodge, reload, pause;
    // menus
    public int navV, navH;
    public bool submit, back;

    // toque
    public int moveFinger = -1, lookFinger = -1;
    public Vector2 joyOrigin, joyPos; // coordenadas virtuais (altura 720, origem no topo)
    public bool touchAimToggle;
    readonly Dictionary<int, int> fingerRole = new Dictionary<int, int>();
    bool tMelee, tDodge, tPause;
    float prevNavY, prevNavX, lastTouchTime = -10f;

    public static float S { get { return Screen.height / 720f; } }
    public static float VW { get { return Screen.width / S; } }

    // Botões de toque: x, y (centro, virtual) e raio. Ordem: tiro, espada, esquiva, mira, pausa.
    public static readonly string[] TouchLabels = { "TIRO", "ESPADA", "ESQUIVA", "MIRA", "II" };
    public static Vector3[] TouchButtons()
    {
        float w = VW;
        return new[]
        {
            new Vector3(w - 115, 590, 62),
            new Vector3(w - 255, 630, 46),
            new Vector3(w - 120, 440, 44),
            new Vector3(w - 260, 495, 40),
            new Vector3(w - 52, 52, 32),
        };
    }

    public bool TouchHeld(int button)
    {
        foreach (KeyValuePair<int, int> kv in fingerRole) if (kv.Value == button) return true;
        return false;
    }

    int HitButton(Vector2 g)
    {
        Vector3[] bs = TouchButtons();
        for (int i = 0; i < bs.Length; i++)
            if ((g - new Vector2(bs[i].x, bs[i].y)).magnitude < bs[i].z * 1.15f) return i + 1;
        return 0;
    }

    public InputHub()
    {
#if ENABLE_INPUT_SYSTEM
        EnhancedTouchSupport.Enable();
#endif
    }

    static Vector2 DZ(Vector2 v)
    {
        float m = v.magnitude;
        if (m < 0.18f) return Vector2.zero;
        return v / m * Mathf.Min(1f, (m - 0.18f) / 0.82f);
    }

    public void ResetTouches()
    {
        fingerRole.Clear();
        moveFinger = lookFinger = -1;
    }

    void TouchBegan(int id, Vector2 g, bool playing)
    {
        lastTouchTime = Time.unscaledTime;
        dev = Dev.Touch;
        if (!playing) return;
        int b = HitButton(g);
        if (b > 0)
        {
            fingerRole[id] = b;
            if (b == 2) tMelee = true;
            if (b == 3) tDodge = true;
            if (b == 4) touchAimToggle = !touchAimToggle;
            if (b == 5) tPause = true;
        }
        else if (g.x < VW * 0.42f && moveFinger < 0)
        {
            moveFinger = id; joyOrigin = g; joyPos = g; fingerRole[id] = 10;
        }
        else if (lookFinger < 0)
        {
            lookFinger = id; fingerRole[id] = 11;
        }
    }

    void TouchMoved(int id, Vector2 g, Vector2 deltaPx)
    {
        lastTouchTime = Time.unscaledTime;
        if (id == moveFinger) joyPos = g;
        else if (id == lookFinger) lookDelta += deltaPx;
    }

    void TouchEnded(int id)
    {
        if (id == moveFinger) moveFinger = -1;
        if (id == lookFinger) lookFinger = -1;
        fingerRole.Remove(id);
    }

    public void Update(bool playing)
    {
        move = stickLook = lookDelta = Vector2.zero;
        shoot = aim = melee = dodge = reload = pause = false;
        navV = navH = 0;
        submit = back = false;
        if (!playing) ResetTouches();

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        Mouse ms = Mouse.current;
        Gamepad gp = Gamepad.current;

        if (kb != null)
        {
            if (kb.anyKey.wasPressedThisFrame) dev = Dev.Kb;
            move.x += (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
            move.y += (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
            stickLook.x += (kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0);
            stickLook.y += (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0);
            shoot |= kb.kKey.isPressed;
            aim |= kb.lKey.isPressed;
            melee |= kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame;
            dodge |= kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
            reload |= kb.rKey.wasPressedThisFrame;
            pause |= kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) navV = -1;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) navV = 1;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) navH = -1;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) navH = 1;
            submit |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || (!playing && kb.spaceKey.wasPressedThisFrame);
            back |= kb.escapeKey.wasPressedThisFrame;
        }

        if (ms != null && Time.unscaledTime - lastTouchTime > 1f)
        {
            Vector2 md = ms.delta.ReadValue();
            if (ms.leftButton.wasPressedThisFrame || ms.rightButton.wasPressedThisFrame || md.sqrMagnitude > 9f) dev = Dev.Kb;
            if (dev == Dev.Kb)
            {
                shoot |= ms.leftButton.isPressed;
                aim |= ms.rightButton.isPressed;
                melee |= ms.middleButton.wasPressedThisFrame;
                if (playing && Cursor.lockState == CursorLockMode.Locked) lookDelta += md;
            }
        }

        if (gp != null)
        {
            Vector2 ls = gp.leftStick.ReadValue(), rs = gp.rightStick.ReadValue();
            bool any = ls.magnitude > 0.5f || rs.magnitude > 0.5f || gp.buttonSouth.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame
                       || gp.buttonWest.wasPressedThisFrame || gp.buttonNorth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame
                       || gp.rightTrigger.wasPressedThisFrame || gp.leftTrigger.wasPressedThisFrame
                       || gp.dpad.up.wasPressedThisFrame || gp.dpad.down.wasPressedThisFrame;
            if (any) dev = Dev.Pad;
            move += DZ(ls);
            stickLook += DZ(rs);
            shoot |= gp.rightTrigger.ReadValue() > 0.3f;
            aim |= gp.leftTrigger.ReadValue() > 0.3f || gp.leftShoulder.isPressed;
            melee |= gp.buttonWest.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame;
            dodge |= gp.buttonSouth.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame;
            reload |= gp.buttonNorth.wasPressedThisFrame;
            pause |= gp.startButton.wasPressedThisFrame;
            if (gp.dpad.up.wasPressedThisFrame || (ls.y > 0.6f && prevNavY <= 0.6f)) navV = -1;
            if (gp.dpad.down.wasPressedThisFrame || (ls.y < -0.6f && prevNavY >= -0.6f)) navV = 1;
            if (gp.dpad.left.wasPressedThisFrame || (ls.x < -0.6f && prevNavX >= -0.6f)) navH = -1;
            if (gp.dpad.right.wasPressedThisFrame || (ls.x > 0.6f && prevNavX <= 0.6f)) navH = 1;
            prevNavY = ls.y; prevNavX = ls.x;
            submit |= gp.buttonSouth.wasPressedThisFrame;
            back |= gp.buttonEast.wasPressedThisFrame;
        }

        foreach (ETouch t in ETouch.activeTouches)
        {
            Vector2 sp = t.screenPosition;
            Vector2 g = new Vector2(sp.x / S, (Screen.height - sp.y) / S);
            int id = t.touchId;
            ETouchPhase ph = t.phase;
            if (ph == ETouchPhase.Began) TouchBegan(id, g, playing);
            else if (ph == ETouchPhase.Moved || ph == ETouchPhase.Stationary) TouchMoved(id, g, t.delta);
            else if (ph == ETouchPhase.Ended || ph == ETouchPhase.Canceled) TouchEnded(id);
        }
#else
        // Sistema antigo (sem controle): teclado, mouse e toque.
        if (Input.anyKeyDown && !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1)) dev = Dev.Kb;
        move.x += (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        move.y += (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        stickLook.x += (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        stickLook.y += (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
        shoot |= Input.GetKey(KeyCode.K);
        aim |= Input.GetKey(KeyCode.L);
        melee |= Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.J);
        dodge |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
        reload |= Input.GetKeyDown(KeyCode.R);
        pause |= Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) navV = -1;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) navV = 1;
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) navH = -1;
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) navH = 1;
        submit |= Input.GetKeyDown(KeyCode.Return) || (!playing && Input.GetKeyDown(KeyCode.Space));
        back |= Input.GetKeyDown(KeyCode.Escape);
        if (Input.touchCount == 0 && Time.unscaledTime - lastTouchTime > 1f)
        {
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) dev = Dev.Kb;
            if (dev == Dev.Kb)
            {
                shoot |= Input.GetMouseButton(0);
                aim |= Input.GetMouseButton(1);
                melee |= Input.GetMouseButtonDown(2);
                if (playing && Cursor.lockState == CursorLockMode.Locked)
                    lookDelta += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 20f;
            }
        }
        for (int i = 0; i < Input.touchCount; i++)
        {
            UnityEngine.Touch t = Input.GetTouch(i);
            Vector2 g = new Vector2(t.position.x / S, (Screen.height - t.position.y) / S);
            if (t.phase == UnityEngine.TouchPhase.Began) TouchBegan(t.fingerId, g, playing);
            else if (t.phase == UnityEngine.TouchPhase.Moved || t.phase == UnityEngine.TouchPhase.Stationary) TouchMoved(t.fingerId, g, t.deltaPosition);
            else TouchEnded(t.fingerId);
        }
#endif

        if (playing)
        {
            if (moveFinger >= 0)
            {
                Vector2 d = joyPos - joyOrigin;
                const float m = 60f;
                if (d.magnitude > m) d = d.normalized * m;
                move += new Vector2(d.x / m, -d.y / m);
            }
            shoot |= TouchHeld(1);
            aim |= touchAimToggle;
            melee |= tMelee;
            dodge |= tDodge;
            pause |= tPause;
        }
        tMelee = tDodge = tPause = false;
        if (move.magnitude > 1f) move.Normalize();
    }
}
