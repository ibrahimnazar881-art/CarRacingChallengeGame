using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click project setup:  Racing > 1. Build Entire Project
/// Creates sprite import settings, material, animations, prefabs, the AudioManager prefab,
/// the three scenes (MainMenu, Gameplay, Results), all UI, Build Settings and Player Settings.
/// Safe to run again: everything is rebuilt from scratch.
/// </summary>
public static class ProjectBuilder
{
    const string ScenesFolder = "Assets/Scenes";
    const string MainMenuPath = ScenesFolder + "/MainMenu.unity";
    const string GameplayPath = ScenesFolder + "/Gameplay.unity";
    const string ResultsPath = ScenesFolder + "/Results.unity";

    // loaded assets
    static Sprite sprCar, sprFlame, sprCoin, sprNitro, sprCone, sprBarrier, sprCircle, sprWhite, sprMenuBg;
    static Material unlit;
    static RuntimeAnimatorController coinCtrl, pulseCtrl, flameCtrl;
    static GameObject prefabPlayer, prefabCoin, prefabNitro, prefabCone, prefabBarrier, prefabCheckpoint;
    static Font uiFont;

    // colours
    static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
    static readonly Color PanelDark = new Color(0f, 0f, 0f, 0.5f);
    static readonly Color BtnGreen = new Color(0.15f, 0.65f, 0.3f);
    static readonly Color BtnBlue = new Color(0.15f, 0.4f, 0.85f);
    static readonly Color BtnRed = new Color(0.8f, 0.2f, 0.2f);
    static readonly Color BtnGrey = new Color(0.35f, 0.38f, 0.45f);

    // =========================================================== menu entries
    [MenuItem("Racing/1. Build Entire Project")]
    public static void BuildAll()
    {
        try
        {
            Step("Creating folders", 0.05f);
            EnsureFolders();
            Step("Importing sprites", 0.12f);
            FixSpriteImports();
            LoadSprites();
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            unlit = CreateUnlitMaterial();
            Step("Creating animations", 0.25f);
            CreateAnimations();
            Step("Creating prefabs", 0.35f);
            CreatePrefabs();
            CreateAudioManagerPrefab();
            Step("Building MainMenu scene", 0.5f);
            CreateMainMenuScene();
            Step("Building Gameplay scene (track)", 0.65f);
            CreateGameplayScene();
            Step("Building Results scene", 0.85f);
            CreateResultsScene();
            Step("Build & player settings", 0.95f);
            SetBuildSettings();
            SetPlayerSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MainMenuPath);
            Debug.Log("[ProjectBuilder] Done. Open scene MainMenu and press Play.");
            EditorUtility.DisplayDialog("Car Racing Challenge", "Project built successfully.\n\nOpen the MainMenu scene and press Play.\nThen use Racing > 3. Validate Requirements.", "OK");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[ProjectBuilder] Failed: " + e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("Racing/2. Build Windows Executable")]
    public static void BuildWindows()
    {
        if (!File.Exists(MainMenuPath)) { Debug.LogError("Run Racing > 1. Build Entire Project first."); return; }
        BuildPlayerOptions opts = new BuildPlayerOptions();
        opts.scenes = new[] { MainMenuPath, GameplayPath, ResultsPath };
        opts.locationPathName = "Builds/Windows/CarRacingChallenge.exe";
        opts.target = BuildTarget.StandaloneWindows64;
        opts.options = BuildOptions.None;
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[ProjectBuilder] Build result: " + report.summary.result + "  ->  " + opts.locationPathName);
    }

    [MenuItem("Racing/3. Validate Requirements")]
    public static void Validate()
    {
        int scripts = Directory.GetFiles("Assets/Scripts", "*.cs").Length;
        int prefabs = Directory.Exists("Assets/Prefabs") ? Directory.GetFiles("Assets/Prefabs", "*.prefab").Length : 0;
        int clips = Directory.Exists("Assets/Animations") ? Directory.GetFiles("Assets/Animations", "*.anim").Length : 0;
        int sounds = Directory.Exists("Assets/Audio") ? Directory.GetFiles("Assets/Audio", "*.wav").Length : 0;
        int scenes = EditorBuildSettings.scenes.Length;
        string r = "[Requirements check]\n"
            + "Scenes in Build Settings (>=3): " + scenes + "\n"
            + "C# scripts (>=5): " + scripts + "\n"
            + "Prefabs (>=3): " + prefabs + "\n"
            + "Animation clips (>=2): " + clips + "\n"
            + "Sound effects (>=2): " + sounds + "\n"
            + "Input actions (>=2): 5 (throttle, steer, brake, nitro, pause) in GameInput.cs\n"
            + "Remaining items (UI count, collisions, build, gameplay) must be verified by playing - see Documentation/TestingChecklist.md";
        Debug.Log(r);
    }

    static void Step(string message, float progress)
    {
        EditorUtility.DisplayProgressBar("Car Racing Challenge", message, progress);
    }

    // =========================================================== setup helpers
    static void EnsureFolders()
    {
        string[] dirs =
        {
            "Assets/Scenes", "Assets/Prefabs", "Assets/Animations", "Assets/Materials", "Assets/Resources",
            "Assets/Sprites/Track", "Assets/Sprites/Cars", "Assets/Sprites/Environment", "Assets/Sprites/UI", "Assets/Sprites/Effects"
        };
        foreach (string d in dirs) Directory.CreateDirectory(d);
        AssetDatabase.Refresh();
    }

    static void FixSpriteImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;

            string n = Path.GetFileNameWithoutExtension(path);
            float ppu = 100f;
            if (n == "Circle") ppu = 128f;      // 1 world unit diameter
            else if (n == "White") ppu = 4f;    // 1x1 world unit

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }

    static Sprite LoadSprite(string path)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) throw new System.Exception("Missing sprite: " + path + " (copy the whole Assets folder from the zip).");
        return s;
    }

    static void LoadSprites()
    {
        sprCar = LoadSprite("Assets/Sprites/Cars/PlayerCar.png");
        sprFlame = LoadSprite("Assets/Sprites/Effects/NitroFlame.png");
        sprCoin = LoadSprite("Assets/Sprites/Environment/Coin.png");
        sprNitro = LoadSprite("Assets/Sprites/Environment/NitroPickup.png");
        sprCone = LoadSprite("Assets/Sprites/Environment/TrafficCone.png");
        sprBarrier = LoadSprite("Assets/Sprites/Environment/RoadBarrier.png");
        sprCircle = LoadSprite("Assets/Sprites/Environment/Circle.png");
        sprWhite = LoadSprite("Assets/Sprites/UI/White.png");
        sprMenuBg = LoadSprite("Assets/Sprites/UI/MenuBackground.png");
    }

    static Material CreateUnlitMaterial()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        m.name = "SpriteUnlit";
        string path = "Assets/Materials/SpriteUnlit.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // =========================================================== animations
    static RuntimeAnimatorController MakeController(AnimationClip clip)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string clipPath = "Assets/Animations/" + clip.name + ".anim";
        AssetDatabase.DeleteAsset(clipPath);
        AssetDatabase.CreateAsset(clip, clipPath);

        string ctrlPath = "Assets/Animations/" + clip.name + ".controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        return AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, clip);
    }

    static void CreateAnimations()
    {
        // 1) Coin spin: scale X squeezes to nearly zero and back, which reads as a rotating coin from the top.
        AnimationClip spin = new AnimationClip();
        spin.name = "CoinSpin";
        spin.frameRate = 30f;
        spin.SetCurve("", typeof(Transform), "localScale.x",
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 0.12f), new Keyframe(0.8f, 1f)));
        coinCtrl = MakeController(spin);

        // 2) Nitro pickup pulse
        AnimationClip pulse = new AnimationClip();
        pulse.name = "NitroPickupPulse";
        pulse.frameRate = 30f;
        AnimationCurve grow = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 1.25f), new Keyframe(0.8f, 1f));
        pulse.SetCurve("", typeof(Transform), "localScale.x", grow);
        pulse.SetCurve("", typeof(Transform), "localScale.y", grow);
        pulseCtrl = MakeController(pulse);

        // 3) Nitro flame flicker on the car
        AnimationClip flame = new AnimationClip();
        flame.name = "NitroFlameFlicker";
        flame.frameRate = 30f;
        flame.SetCurve("", typeof(Transform), "localScale.y",
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.08f, 1.3f), new Keyframe(0.16f, 0.85f), new Keyframe(0.25f, 1f)));
        flame.SetCurve("", typeof(Transform), "localScale.x",
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.08f, 0.9f), new Keyframe(0.16f, 1.08f), new Keyframe(0.25f, 1f)));
        flameCtrl = MakeController(flame);
    }

    // =========================================================== prefabs
    static SpriteRenderer AddSprite(GameObject go, Sprite sprite, int order)
    {
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = unlit;
        sr.sortingOrder = order;
        return sr;
    }

    static GameObject SavePrefab(GameObject temp, string name)
    {
        string path = "Assets/Prefabs/" + name + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    static void CreatePrefabs()
    {
        // --- Coin ---
        GameObject coin = new GameObject("Coin");
        CircleCollider2D coinCol = coin.AddComponent<CircleCollider2D>();
        coinCol.isTrigger = true;
        coinCol.radius = 0.38f;
        coin.AddComponent<Coin>();
        GameObject coinVisual = new GameObject("Visual");
        coinVisual.transform.SetParent(coin.transform, false);
        AddSprite(coinVisual, sprCoin, 10);
        coinVisual.AddComponent<Animator>().runtimeAnimatorController = coinCtrl;
        prefabCoin = SavePrefab(coin, "Coin");

        // --- NitroPickup ---
        GameObject nitro = new GameObject("NitroPickup");
        CircleCollider2D nitroCol = nitro.AddComponent<CircleCollider2D>();
        nitroCol.isTrigger = true;
        nitroCol.radius = 0.45f;
        nitro.AddComponent<NitroPickup>();
        GameObject nitroVisual = new GameObject("Visual");
        nitroVisual.transform.SetParent(nitro.transform, false);
        AddSprite(nitroVisual, sprNitro, 10);
        nitroVisual.AddComponent<Animator>().runtimeAnimatorController = pulseCtrl;
        prefabNitro = SavePrefab(nitro, "NitroPickup");

        // --- TrafficCone (dynamic, can be knocked around) ---
        GameObject cone = new GameObject("TrafficCone");
        AddSprite(cone, sprCone, 4);
        Rigidbody2D coneBody = cone.AddComponent<Rigidbody2D>();
        coneBody.gravityScale = 0f;
        coneBody.mass = 0.4f;
        coneBody.linearDamping = 3f;
        coneBody.angularDamping = 3f;
        CircleCollider2D coneCol = cone.AddComponent<CircleCollider2D>();
        coneCol.radius = 0.26f;
        cone.AddComponent<ObstacleController>().SetDamage(6f);
        prefabCone = SavePrefab(cone, "TrafficCone");

        // --- RoadBarrier (static concrete block) ---
        GameObject barrier = new GameObject("RoadBarrier");
        AddSprite(barrier, sprBarrier, 4);
        BoxCollider2D barrierCol = barrier.AddComponent<BoxCollider2D>();
        barrierCol.size = new Vector2(1.5f, 0.42f);
        barrier.AddComponent<ObstacleController>().SetDamage(12f);
        prefabBarrier = SavePrefab(barrier, "RoadBarrier");

        // --- Checkpoint (invisible trigger) ---
        GameObject checkpoint = new GameObject("Checkpoint");
        BoxCollider2D cpCol = checkpoint.AddComponent<BoxCollider2D>();
        cpCol.isTrigger = true;
        cpCol.size = new Vector2(10f, 1.5f);
        checkpoint.AddComponent<Checkpoint>();
        prefabCheckpoint = SavePrefab(checkpoint, "Checkpoint");

        // --- PlayerCar ---
        GameObject car = new GameObject("PlayerCar");
        car.tag = "Player";
        AddSprite(car, sprCar, 20);

        Rigidbody2D rb = car.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.mass = 1f;
        rb.linearDamping = 1f;
        rb.angularDamping = 2f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D box = car.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.95f, 2.0f);

        car.AddComponent<CarController>();
        car.AddComponent<CarHealth>();
        NitroController nitroCtrl = car.AddComponent<NitroController>();
        car.AddComponent<CoinCollector>();

        GameObject shadow = new GameObject("Shadow");
        shadow.transform.SetParent(car.transform, false);
        shadow.transform.localPosition = new Vector3(0.12f, -0.12f, 0f);
        shadow.transform.localScale = new Vector3(1.2f, 2.3f, 1f);
        SpriteRenderer shadowSr = AddSprite(shadow, sprCircle, 18);
        shadowSr.color = new Color(0f, 0f, 0f, 0.28f);

        GameObject flame = new GameObject("NitroFlame");
        flame.transform.SetParent(car.transform, false);
        flame.transform.localPosition = new Vector3(0f, -1.6f, 0f);
        AddSprite(flame, sprFlame, 19);
        flame.AddComponent<Animator>().runtimeAnimatorController = flameCtrl;
        flame.SetActive(false);
        nitroCtrl.flameVisual = flame;

        prefabPlayer = SavePrefab(car, "PlayerCar");
    }

    static AudioClip Clip(string file)
    {
        AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + file);
        if (c == null) Debug.LogWarning("Missing audio clip: " + file);
        return c;
    }

    static void CreateAudioManagerPrefab()
    {
        GameObject go = new GameObject("AudioManager");
        AudioManager am = go.AddComponent<AudioManager>();
        am.engineLoop = Clip("EngineLoop.wav");
        am.collision = Clip("Collision.wav");
        am.coin = Clip("Coin.wav");
        am.nitro = Clip("Nitro.wav");
        am.button = Clip("ButtonClick.wav");
        am.victory = Clip("Victory.wav");
        am.gameOver = Clip("GameOver.wav");
        am.countdownBeep = Clip("CountdownBeep.wav");
        am.countdownGo = Clip("CountdownGo.wav");
        string path = "Assets/Resources/AudioManager.prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    // =========================================================== scenes
    static Scene NewScene()
    {
        return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    static Camera AddCamera(Color background)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 9f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        go.AddComponent<AudioListener>();
        return cam;
    }

    static void AddEventSystem()
    {
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.UI.InputSystemUIInputModule module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    static void CreateMainMenuScene()
    {
        Scene scene = NewScene();
        AddCamera(new Color(0.05f, 0.08f, 0.12f));
        Canvas canvas = MakeCanvas("MenuCanvas");
        AddEventSystem();
        Transform c = canvas.transform;

        Image bg = Img("Background", c, Color.white, sprMenuBg);
        Stretch(bg.rectTransform);
        Image shade = Img("Shade", c, new Color(0f, 0f, 0f, 0.38f));
        Stretch(shade.rectTransform);

        Image stripeTop = Img("Stripe_Red", c, new Color(0.9f, 0.1f, 0.1f));
        Place(stripeTop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(2200f, 16f));
        Image stripeWhite = Img("Stripe_White", c, Color.white);
        Place(stripeWhite.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(2200f, 8f));

        Text title = Txt("Title_Car", c, "CAR RACING", 150, Gold, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -190f), new Vector2(1700f, 200f));
        Text subtitle = Txt("Title_Challenge", c, "CHALLENGE", 100, new Color(0.95f, 0.25f, 0.25f), TextAnchor.MiddleCenter);
        Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1700f, 140f));

        Vector2 mid = new Vector2(0.5f, 0.5f);
        Vector2 btnSize = new Vector2(460f, 84f);
        Button play = Btn("PlayButton", c, "PLAY", mid, new Vector2(0f, 40f), btnSize, BtnGreen);
        Button instr = Btn("InstructionsButton", c, "INSTRUCTIONS", mid, new Vector2(0f, -60f), btnSize, BtnBlue);
        Button settings = Btn("SettingsButton", c, "SETTINGS", mid, new Vector2(0f, -160f), btnSize, BtnGrey);
        Button exit = Btn("ExitButton", c, "EXIT", mid, new Vector2(0f, -260f), btnSize, BtnRed);

        
        // Instructions panel
        Image instrPanel = Img("InstructionsPanel", c, new Color(0.04f, 0.06f, 0.1f, 0.97f));
        instrPanel.raycastTarget = true;
        Place(instrPanel.rectTransform, mid, mid, Vector2.zero, new Vector2(1150f, 800f));
        Text instrTitle = Txt("Title", instrPanel.transform, "HOW TO PLAY", 70, Gold, TextAnchor.MiddleCenter);
        Place(instrTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 90f));
        Text instrBody = Txt("Body", instrPanel.transform,
            "W / Up Arrow  -  Accelerate\nS / Down Arrow  -  Reverse\nA / Left Arrow  -  Turn left\nD / Right Arrow  -  Turn right\nSpace  -  Brake\nShift  -  Nitro boost\nEsc  -  Pause\n\n" +
            "GOAL: complete 3 laps before the timer runs out.\nCollect coins and nitro pickups. Avoid barriers and cones!\nIf your health reaches zero, the race is over.",
            34, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
        Place(instrBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1000f, 520f));
        Button instrClose = Btn("CloseButton", instrPanel.transform, "BACK", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(300f, 76f), BtnRed);

        // Settings panel
        Image setPanel = Img("SettingsPanel", c, new Color(0.04f, 0.06f, 0.1f, 0.97f));
        setPanel.raycastTarget = true;
        Place(setPanel.rectTransform, mid, mid, Vector2.zero, new Vector2(900f, 520f));
        Text setTitle = Txt("Title", setPanel.transform, "SETTINGS", 70, Gold, TextAnchor.MiddleCenter);
        Place(setTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(800f, 90f));
        Text volLabel = Txt("VolumeLabel", setPanel.transform, "MASTER VOLUME", 38, Color.white, TextAnchor.MiddleCenter);
        Place(volLabel.rectTransform, mid, mid, new Vector2(0f, 40f), new Vector2(700f, 60f));
        Slider slider = MakeSlider(setPanel.transform, new Vector2(0f, -30f), new Vector2(600f, 40f));
        Button setClose = Btn("CloseButton", setPanel.transform, "BACK", new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(300f, 76f), BtnRed);

        MainMenuUI menu = new GameObject("MenuUI").AddComponent<MainMenuUI>();
        menu.playButton = play;
        menu.instructionsButton = instr;
        menu.settingsButton = settings;
        menu.exitButton = exit;
        menu.closeInstructionsButton = instrClose;
        menu.closeSettingsButton = setClose;
        menu.instructionsPanel = instrPanel.gameObject;
        menu.settingsPanel = setPanel.gameObject;
        menu.volumeSlider = slider;

        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    static void CreateGameplayScene()
    {
        Scene scene = NewScene();
        Camera cam = AddCamera(new Color(0.22f, 0.5f, 0.22f));
        CarCameraFollow follow = cam.gameObject.AddComponent<CarCameraFollow>();

        TrackBuilder.Prefabs set = new TrackBuilder.Prefabs();
        set.coin = prefabCoin;
        set.nitro = prefabNitro;
        set.cone = prefabCone;
        set.barrier = prefabBarrier;
        set.checkpoint = prefabCheckpoint;
        TrackBuilder.Result track = TrackBuilder.Build(unlit, sprCircle, set);

        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefabPlayer);
        player.transform.SetPositionAndRotation(new Vector3(track.spawnPosition.x, track.spawnPosition.y, 0f), Quaternion.Euler(0f, 0f, track.spawnAngle));
        follow.target = player.transform;

        new GameObject("RaceManager").AddComponent<RaceManager>();

        Canvas canvas = MakeCanvas("HUDCanvas");
        AddEventSystem();
        BuildHud(canvas.transform);

        Physics2D.gravity = Vector2.zero;
        EditorSceneManager.SaveScene(scene, GameplayPath);
    }

    static void BuildHud(Transform c)
    {
        GameUIManager ui = new GameObject("GameUI").AddComponent<GameUIManager>();
        Vector2 tl = new Vector2(0f, 1f), tr = new Vector2(1f, 1f), tc = new Vector2(0.5f, 1f);
        Vector2 bl = new Vector2(0f, 0f), br = new Vector2(1f, 0f), mid = new Vector2(0.5f, 0.5f);

        // Top-left: lap + score
        Image p1 = Img("Panel_LapScore", c, PanelDark);
        Place(p1.rectTransform, tl, tl, new Vector2(30f, -30f), new Vector2(440f, 150f));
        ui.lapText = Txt("LapText", p1.transform, "LAP 1/3", 62, Color.white, TextAnchor.MiddleLeft);
        Place(ui.lapText.rectTransform, tl, tl, new Vector2(24f, -12f), new Vector2(400f, 80f));
        ui.scoreText = Txt("ScoreText", p1.transform, "SCORE  0", 38, Gold, TextAnchor.MiddleLeft);
        Place(ui.scoreText.rectTransform, tl, tl, new Vector2(24f, -92f), new Vector2(400f, 50f));

        // Top-center: timer
        Image p2 = Img("Panel_Timer", c, PanelDark);
        Place(p2.rectTransform, tc, tc, new Vector2(0f, -30f), new Vector2(300f, 110f));
        ui.timerText = Txt("TimerText", p2.transform, "01:30", 76, Color.white, TextAnchor.MiddleCenter);
        Stretch(ui.timerText.rectTransform);

        // Top-right: health
        Image p3 = Img("Panel_Health", c, PanelDark);
        Place(p3.rectTransform, tr, tr, new Vector2(-30f, -30f), new Vector2(440f, 120f));
        Text hl = Txt("HealthLabel", p3.transform, "HEALTH", 30, Color.white, TextAnchor.MiddleLeft);
        Place(hl.rectTransform, tl, tl, new Vector2(20f, -10f), new Vector2(200f, 40f));
        ui.healthText = Txt("HealthText", p3.transform, "100%", 30, Color.white, TextAnchor.MiddleRight);
        Place(ui.healthText.rectTransform, tr, tr, new Vector2(-20f, -10f), new Vector2(200f, 40f));
        ui.healthFill = Bar("HealthBar", p3.transform, tl, tl, new Vector2(20f, -62f), new Vector2(400f, 36f), new Color(0.1f, 0.1f, 0.1f, 0.9f), new Color(0.2f, 0.85f, 0.3f));

        // Bottom-left: speed
        Image p4 = Img("Panel_Speed", c, PanelDark);
        Place(p4.rectTransform, bl, bl, new Vector2(30f, 30f), new Vector2(380f, 150f));
        ui.speedText = Txt("SpeedText", p4.transform, "000", 100, Color.white, TextAnchor.MiddleRight);
        Place(ui.speedText.rectTransform, tl, tl, new Vector2(10f, -10f), new Vector2(250f, 130f));
        Text unit = Txt("SpeedUnit", p4.transform, "KM/H", 34, Gold, TextAnchor.MiddleLeft);
        Place(unit.rectTransform, tl, tl, new Vector2(270f, -70f), new Vector2(110f, 50f));

        // Bottom-right: nitro
        Image p5 = Img("Panel_Nitro", c, PanelDark);
        Place(p5.rectTransform, br, br, new Vector2(-30f, 30f), new Vector2(480f, 120f));
        Text nl = Txt("NitroLabel", p5.transform, "NITRO  (SHIFT)", 30, new Color(0.5f, 0.8f, 1f), TextAnchor.MiddleLeft);
        Place(nl.rectTransform, tl, tl, new Vector2(20f, -10f), new Vector2(400f, 40f));
        ui.nitroFill = Bar("NitroBar", p5.transform, tl, tl, new Vector2(20f, -62f), new Vector2(440f, 36f), new Color(0.1f, 0.1f, 0.1f, 0.9f), new Color(0.2f, 0.6f, 1f));

        // Centre: countdown + lap banner
        ui.countdownText = Txt("CountdownText", c, "", 230, Gold, TextAnchor.MiddleCenter);
        Place(ui.countdownText.rectTransform, mid, mid, new Vector2(0f, 40f), new Vector2(1200f, 320f));
        ui.bannerText = Txt("BannerText", c, "", 74, Color.white, TextAnchor.MiddleCenter);
        Place(ui.bannerText.rectTransform, mid, mid, new Vector2(0f, 280f), new Vector2(1200f, 120f));

        // Pause menu
        Image overlay = Img("PausePanel", c, new Color(0f, 0f, 0f, 0.65f));
        overlay.raycastTarget = true;
        Stretch(overlay.rectTransform);
        Image box = Img("PauseBox", overlay.transform, new Color(0.06f, 0.08f, 0.14f, 0.98f));
        Place(box.rectTransform, mid, mid, Vector2.zero, new Vector2(680f, 640f));
        Text pt = Txt("PauseTitle", box.transform, "PAUSED", 90, Gold, TextAnchor.MiddleCenter);
        Place(pt.rectTransform, tc, tc, new Vector2(0f, -40f), new Vector2(600f, 120f));
        ui.resumeButton = Btn("ResumeButton", box.transform, "RESUME", mid, new Vector2(0f, 40f), new Vector2(440f, 84f), BtnGreen);
        ui.restartButton = Btn("RestartButton", box.transform, "RESTART", mid, new Vector2(0f, -70f), new Vector2(440f, 84f), BtnBlue);
        ui.menuButton = Btn("MainMenuButton", box.transform, "MAIN MENU", mid, new Vector2(0f, -180f), new Vector2(440f, 84f), BtnRed);
        ui.pausePanel = overlay.gameObject;
    }

    static void CreateResultsScene()
    {
        Scene scene = NewScene();
        AddCamera(new Color(0.05f, 0.08f, 0.12f));
        Canvas canvas = MakeCanvas("ResultsCanvas");
        AddEventSystem();
        Transform c = canvas.transform;
        Vector2 mid = new Vector2(0.5f, 0.5f);

        Image bg = Img("Background", c, Color.white, sprMenuBg);
        Stretch(bg.rectTransform);
        Image shade = Img("Shade", c, new Color(0f, 0f, 0f, 0.6f));
        Stretch(shade.rectTransform);

        ResultsUI ui = new GameObject("ResultsUI").AddComponent<ResultsUI>();

        ui.titleText = Txt("TitleText", c, "VICTORY!", 170, Gold, TextAnchor.MiddleCenter);
        Place(ui.titleText.rectTransform, new Vector2(0.5f, 1f), mid, new Vector2(0f, -200f), new Vector2(1600f, 240f));
        ui.reasonText = Txt("ReasonText", c, "", 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Italic);
        Place(ui.reasonText.rectTransform, new Vector2(0.5f, 1f), mid, new Vector2(0f, -340f), new Vector2(1600f, 80f));

        Image box = Img("StatsBox", c, new Color(0f, 0f, 0f, 0.55f));
        Place(box.rectTransform, mid, mid, new Vector2(0f, -30f), new Vector2(900f, 380f));
        ui.scoreText = Txt("ScoreText", box.transform, "Final Score:  0", 60, Gold, TextAnchor.MiddleCenter);
        Place(ui.scoreText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(850f, 90f));
        ui.lapsText = Txt("LapsText", box.transform, "Laps Completed:  0 / 3", 44, Color.white, TextAnchor.MiddleCenter);
        Place(ui.lapsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(850f, 60f));
        ui.coinsText = Txt("CoinsText", box.transform, "Coins Collected:  0", 44, Color.white, TextAnchor.MiddleCenter);
        Place(ui.coinsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(850f, 60f));
        ui.timeText = Txt("TimeText", box.transform, "Time Left:  00:00", 44, Color.white, TextAnchor.MiddleCenter);
        Place(ui.timeText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -275f), new Vector2(850f, 60f));

        ui.restartButton = Btn("RestartButton", c, "RESTART", mid, new Vector2(-250f, -330f), new Vector2(440f, 90f), BtnGreen);
        ui.menuButton = Btn("MainMenuButton", c, "MAIN MENU", mid, new Vector2(250f, -330f), new Vector2(440f, 90f), BtnBlue);

        EditorSceneManager.SaveScene(scene, ResultsPath);
    }

    static void SetBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(GameplayPath, true),
            new EditorBuildSettingsScene(ResultsPath, true)
        };
    }

    static void SetPlayerSettings()
    {
        PlayerSettings.productName = "Car Racing Challenge";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
    }

    // =========================================================== UI helpers
    static GameObject UIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static RectTransform Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    static Canvas MakeCanvas(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static Image Img(string name, Transform parent, Color color, Sprite sprite = null)
    {
        GameObject go = UIObject(name, parent);
        Image image = go.AddComponent<Image>();
        image.sprite = sprite != null ? sprite : sprWhite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Text Txt(string name, Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style = FontStyle.Bold)
    {
        GameObject go = UIObject(name, parent);
        Text t = go.AddComponent<Text>();
        t.font = uiFont;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        outline.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    static Button Btn(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = UIObject(name, parent);
        Place(go.GetComponent<RectTransform>(), anchor, new Vector2(0.5f, 0.5f), pos, size);
        Image image = go.AddComponent<Image>();
        image.sprite = sprWhite;
        image.color = color;
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock cb = button.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
        cb.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        cb.selectedColor = Color.white;
        button.colors = cb;
        Text t = Txt("Label", go.transform, label, 40, Color.white, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        return button;
    }

    static Image Bar(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color background, Color fillColor)
    {
        Image back = Img(name, parent, background);
        Place(back.rectTransform, anchor, pivot, pos, size);
        Image fill = Img("Fill", back.transform, fillColor);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = new Vector2(4f, 4f);
        fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        return fill;
    }

    static Slider MakeSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject root = UIObject("VolumeSlider", parent);
        Place(root.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

        Image back = Img("Background", root.transform, new Color(0.2f, 0.22f, 0.28f, 1f));
        back.raycastTarget = true;
        Stretch(back.rectTransform);

        GameObject fillArea = UIObject("Fill Area", root.transform);
        RectTransform fa = fillArea.GetComponent<RectTransform>();
        fa.anchorMin = Vector2.zero;
        fa.anchorMax = Vector2.one;
        fa.offsetMin = new Vector2(8f, 8f);
        fa.offsetMax = new Vector2(-8f, -8f);
        Image fill = Img("Fill", fillArea.transform, new Color(0.2f, 0.7f, 1f));
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(0f, 1f);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;

        GameObject handleArea = UIObject("Handle Slide Area", root.transform);
        RectTransform ha = handleArea.GetComponent<RectTransform>();
        ha.anchorMin = Vector2.zero;
        ha.anchorMax = Vector2.one;
        ha.offsetMin = new Vector2(14f, 0f);
        ha.offsetMax = new Vector2(-14f, 0f);
        Image handle = Img("Handle", handleArea.transform, Color.white);
        handle.raycastTarget = true;
        handle.rectTransform.anchorMin = new Vector2(0f, 0f);
        handle.rectTransform.anchorMax = new Vector2(0f, 1f);
        handle.rectTransform.sizeDelta = new Vector2(28f, 20f);

        Slider slider = root.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }
}
