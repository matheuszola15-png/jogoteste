using UnityEngine;
using UnityEngine.Rendering;

// Núcleo do jogo: estados, câmera, luzes e laço principal.
public partial class Game : MonoBehaviour
{
    public enum St { City, Play, Pause, Result }
    public St state = St.City;

    SaveData save;
    Camera cam;
    Light sun, flashL, fireL;
    Transform lvlRoot, cityRoot;
    InputHub inp;
    Sfx sfx;
    System.Action pending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
    }

    static float R(float a, float b) { return Random.Range(a, b); }
    static int RI(int a, int b) { return Random.Range(a, b + 1); }
    static float AngLerp(float a, float b, float t)
    {
        float d = Mathf.Repeat(b - a + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
        return a + d * t;
    }

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;

        Mk.Init();
        save = SaveData.Load();
        inp = new InputHub();
        sfx = gameObject.AddComponent<Sfx>();

        GameObject cgo = new GameObject("Camera");
        cgo.tag = "MainCamera";
        cam = cgo.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.allowHDR = true;
        cam.fieldOfView = 60f;
        cgo.AddComponent<AudioListener>();

        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.shadowBias = 0.04f;
        sun.shadowNormalBias = 0.3f;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.shadowCascades = 2;

        flashL = new GameObject("MuzzleLight").AddComponent<Light>();
        flashL.type = LightType.Point;
        flashL.range = 9f;
        flashL.color = D.Hex(0xffc070);
        flashL.intensity = 0f;
        fireL = new GameObject("FireLight").AddComponent<Light>();
        fireL.type = LightType.Point;
        fireL.range = 16f;
        fireL.color = D.Hex(0xff8a30);
        fireL.intensity = 0f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;

        lvlRoot = new GameObject("Level").transform;
        cityRoot = new GameObject("City").transform;
        BuildPlayer();
        GoCity();
    }

    void Update()
    {
        float rdt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        St before = state;
        inp.Update(state == St.Play);
        if (state == St.Play)
        {
            UpdateCursor();
            UpdatePlay(rdt);
        }
        else if (state == St.City) UpdateCity(rdt);
        if (before != St.Play) MenuInput();
        if (pending != null)
        {
            System.Action p = pending;
            pending = null;
            p();
        }
    }

    void UpdateCursor()
    {
        bool want = inp.dev == InputHub.Dev.Kb && Application.isFocused && !Application.isMobilePlatform;
        CursorLockMode m = want ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != m) Cursor.lockState = m;
        Cursor.visible = !want;
    }

    void FreeCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && state == St.Play) PauseGame();
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus && state == St.Play && !Application.isEditor) PauseGame();
    }

    void SetFullViewport()
    {
        cam.rect = new Rect(0, 0, 1, 1);
    }
}
