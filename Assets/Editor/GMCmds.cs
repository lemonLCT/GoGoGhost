using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GMCmds
{
    private const string PlayerPanelScriptPath = "Assets/Scripts/UI/PlayerPanel/PlayerPanel.cs";
    private const string TestScenePath = "Assets/Scenes/TestSence.unity";
    private const string PlayerPanelObjectName = "PlayerPanel";
    private const string BattleHudRootName = "BattleHud";
    private const string HealthHeartSpritePath = "Assets/Art/UI/Health/HealthHeart.png";
    private const string CrosshairSpritePath = "Assets/Art/UI/Crosshair.png";
    private const string HandGunIconPath = "Assets/Art/UI/PlayerPanel/WeaponHandGunIcon.png";
    private const string StaffIconPath = "Assets/Art/UI/PlayerPanel/WeaponStaffIcon.png";
    private const string WeaponInfoFolder = "Assets/ScriptableObjects/Weapons";
    private const string WeaponHudPrefabFolder = "Assets/Prefab/UI/WeaponHud";
    private const string HandGunInfoPath = WeaponInfoFolder + "/HandGunWeaponInfo.asset";
    private const string StaffInfoPath = WeaponInfoFolder + "/StaffWeaponInfo.asset";
    private const string HandGunHudPrefabPath = WeaponHudPrefabFolder + "/WeaponHudHandGun.prefab";
    private const string StaffHudPrefabPath = WeaponHudPrefabFolder + "/WeaponHudStaff.prefab";
    private static readonly string[] PlayerHudObjectNames = { "PlayerHUB", "PlayerHUD" };
    private const string RoundedRectName = "Test_Indigo_RoundedRect_30";
    private const string RoundedRectSpritePath = "Assets/Art/UI/RoundedRectWhite.png";
    private const int RoundedRectSpriteWidth = 128;
    private const int RoundedRectSpriteHeight = 64;
    private const int RoundedRectSpriteRadius = 18;

    [MenuItem("GM/UI/PlayerPanel/Setup TestSence PlayerPanel")]
    public static void SetupTestScenePlayerPanel()
    {
        Scene scene = LoadTestScene();
        PlayerPanel panel = GetOrCreatePlayerPanel();
        MovePlayerHudIntoPanel(panel);

        Selection.activeGameObject = panel.gameObject;
        EditorGUIUtility.PingObject(panel.gameObject);
        EditorUtility.SetDirty(panel.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"{PlayerPanelObjectName} is ready in {TestScenePath}.");
    }

    [MenuItem("GM/UI/PlayerPanel/Open")]
    public static void OpenPlayerPanel()
    {
        Scene scene = LoadTestScene();
        PlayerPanel panel = GetOrCreatePlayerPanel();
        panel.OpenPanel(PlayerPanel.PanelKey);

        Selection.activeGameObject = panel.gameObject;
        EditorUtility.SetDirty(panel.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log($"{PlayerPanelObjectName} opened.");
    }

    [MenuItem("GM/UI/PlayerPanel/Close")]
    public static void ClosePlayerPanel()
    {
        Scene scene = LoadTestScene();
        PlayerPanel panel = GetOrCreatePlayerPanel();
        panel.ClosePanel(PlayerPanel.PanelKey);

        Selection.activeGameObject = panel.gameObject;
        EditorUtility.SetDirty(panel.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log($"{PlayerPanelObjectName} closed.");
    }

    [MenuItem("GM/UI/PlayerPanel/Select Script Asset")]
    public static void SelectPlayerPanelScriptAsset()
    {
        MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(PlayerPanelScriptPath);
        if (script == null)
        {
            Debug.LogWarning($"{nameof(PlayerPanel)} script was not found at {PlayerPanelScriptPath}.");
            return;
        }

        Selection.activeObject = script;
        EditorGUIUtility.PingObject(script);
        Debug.Log($"{nameof(PlayerPanel)} script selected: {PlayerPanelScriptPath}.");
    }

    [MenuItem("GM/UI/PlayerPanel/Create Combat HUD")]
    public static void CreatePlayerPanelCombatHud()
    {
        Scene scene = LoadTestScene();
        GameObject panelObject = FindTestSceneGameObject(PlayerPanelObjectName);
        if (panelObject == null)
        {
            Debug.LogWarning($"{PlayerPanelObjectName} was not found in {TestScenePath}.");
            return;
        }

        Transform existingHud = panelObject.transform.Find(BattleHudRootName);
        if (existingHud != null)
        {
            Selection.activeGameObject = existingHud.gameObject;
            EditorGUIUtility.PingObject(existingHud.gameObject);
            Debug.LogWarning($"{BattleHudRootName} already exists. Existing PlayerPanel children were not modified.");
            return;
        }

        Sprite roundedSprite = GetOrCreateRoundedRectSprite();
        Sprite heartSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HealthHeartSpritePath);
        Sprite crosshairSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrosshairSpritePath);

        GameObject root = CreateRectObject(
            BattleHudRootName,
            panelObject.transform,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);
        root.transform.SetAsLastSibling();

        HighFrequencyHudController highFrequencyHud = root.AddComponent<HighFrequencyHudController>();

        Slider healthSlider;
        TMP_Text healthText;
        CreateTopLeftStatus(root.transform, roundedSprite, heartSprite, out healthSlider, out healthText, out Slider chargeSlider);
        TMP_Text timerText = CreateTopCenterTimer(root.transform);
        CreateTopRightBrand(root.transform);
        TMP_Text killText = CreateBottomLeftKills(root.transform, roundedSprite);
        Slider experienceSlider;
        TMP_Text levelText;
        CreateBottomCenterLevel(root.transform, out experienceSlider, out levelText);
        TMP_Text ammoText;
        Image[] ammoPips;
        CreateBottomRightWeapon(root.transform, roundedSprite, out ammoText, out ammoPips);
        CreateCardBar(root.transform, roundedSprite);
        CreateCenterCrosshair(root.transform, crosshairSprite);

        SetObjectReference(highFrequencyHud, "weaponChargeSlider", chargeSlider);
        SetObjectReference(highFrequencyHud, "ammoText", ammoText);
        SetObjectReference(highFrequencyHud, "playerHealthSlider", healthSlider);
        SetObjectReference(highFrequencyHud, "playerHealthText", healthText);
        SetObjectArray(highFrequencyHud, "ammoPips", ammoPips);

        SetObjectReference(highFrequencyHud, "timerText", timerText);
        SetObjectReference(highFrequencyHud, "killText", killText);
        SetObjectReference(highFrequencyHud, "levelText", levelText);
        SetObjectReference(highFrequencyHud, "experienceSlider", experienceSlider);

        Selection.activeGameObject = root;
        EditorGUIUtility.PingObject(root);
        EditorUtility.SetDirty(panelObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"{BattleHudRootName} created under {PlayerPanelObjectName} in {TestScenePath}.");
    }

    [MenuItem("GM/UI/PlayerPanel/Setup Weapon HUD Data")]
    public static void SetupWeaponHudData()
    {
        Scene scene = LoadTestScene();
        EnsureFolder(WeaponInfoFolder);
        EnsureFolder(WeaponHudPrefabFolder);

        Sprite handGunIcon = AssetDatabase.LoadAssetAtPath<Sprite>(HandGunIconPath);
        Sprite staffIcon = AssetDatabase.LoadAssetAtPath<Sprite>(StaffIconPath);
        GameObject handGunHudPrefab = CreateWeaponHudPrefab(HandGunHudPrefabPath, handGunIcon);
        GameObject staffHudPrefab = CreateWeaponHudPrefab(StaffHudPrefabPath, staffIcon);
        WeaponInfo handGunInfo = CreateWeaponInfo(HandGunInfoPath, "Hand Gun", WeaponKind.HandGun, handGunIcon, handGunHudPrefab, 12f, FireMode.FullAuto, 3, 20, 1, 8f);
        WeaponInfo staffInfo = CreateWeaponInfo(StaffInfoPath, "Arcane Staff", WeaponKind.Staff, staffIcon, staffHudPrefab, 24f, FireMode.SemiAuto, 3, 4, 1, 1.25f);

        foreach (WeaponBase weapon in Resources.FindObjectsOfTypeAll<WeaponBase>())
        {
            if (!IsSceneOrPrefabAsset(weapon))
            {
                continue;
            }

            SetObjectReference(weapon, "weaponInfo", weapon is StaffWeapon ? staffInfo : handGunInfo);
            EditorUtility.SetDirty(weapon);
        }
        AssignWeaponInfoToPrefabAssets(handGunInfo, staffInfo);

        GameObject battleHud = FindTestSceneGameObject(BattleHudRootName);
        if (battleHud != null)
        {
            HighFrequencyHudController hud = battleHud.GetComponent<HighFrequencyHudController>();
            if (hud != null)
            {
                Transform weaponHudRoot = GetOrCreateWeaponHudRoot(battleHud.transform);
                SetObjectReference(hud, "weaponHudRoot", weaponHudRoot);
                SetObjectReference(hud, "defaultWeaponHudPrefab", handGunHudPrefab);
            }

            Transform oldWeaponPanel = battleHud.transform.Find("BottomRightWeapon");
            if (oldWeaponPanel != null)
            {
                oldWeaponPanel.gameObject.SetActive(false);
                EditorUtility.SetDirty(oldWeaponPanel.gameObject);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Weapon HUD data, prefabs, icons, and scene references are configured.");
    }

    [MenuItem("GM/UI/Create Test Scene Indigo Rounded Rect")]
    public static void CreateTestSceneIndigoRoundedRect()
    {
        Scene scene = LoadTestScene();
        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        Transform existing = canvas.transform.Find(RoundedRectName);
        GameObject rectObject = existing != null
            ? existing.gameObject
            : new GameObject(RoundedRectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        rectObject.transform.SetParent(canvas.transform, false);

        RectTransform rectTransform = rectObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(260f, 140f);

        Image image = rectObject.GetComponent<Image>();
        image.sprite = GetOrCreateRoundedRectSprite();
        image.type = Image.Type.Sliced;
        image.color = new Color(0.294f, 0f, 0.510f, 0.3f);
        image.raycastTarget = false;

        Selection.activeGameObject = rectObject;
        EditorGUIUtility.PingObject(rectObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"Created {RoundedRectName} in {TestScenePath}.");
    }

    private static Sprite GetOrCreateRoundedRectSprite()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedRectSpritePath);
        if (sprite != null)
        {
            return sprite;
        }

        string directory = Path.GetDirectoryName(RoundedRectSpritePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        Texture2D texture = new Texture2D(RoundedRectSpriteWidth, RoundedRectSpriteHeight, TextureFormat.RGBA32, false);
        for (int y = 0; y < RoundedRectSpriteHeight; y++)
        {
            for (int x = 0; x < RoundedRectSpriteWidth; x++)
            {
                bool inside = IsInsideRoundedRect(
                    x + 0.5f,
                    y + 0.5f,
                    RoundedRectSpriteWidth,
                    RoundedRectSpriteHeight,
                    RoundedRectSpriteRadius);
                texture.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }

        texture.Apply();
        File.WriteAllBytes(RoundedRectSpritePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(RoundedRectSpritePath);
        TextureImporter importer = AssetImporter.GetAtPath(RoundedRectSpritePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = new Vector4(
                RoundedRectSpriteRadius,
                RoundedRectSpriteRadius,
                RoundedRectSpriteRadius,
                RoundedRectSpriteRadius);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedRectSpritePath);
    }

    private static void CreateTopLeftStatus(
        Transform parent,
        Sprite roundedSprite,
        Sprite heartSprite,
        out Slider healthSlider,
        out TMP_Text healthText,
        out Slider chargeSlider)
    {
        GameObject group = CreateRectObject(
            "TopLeftStatus",
            parent,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(28f, -30f),
            new Vector2(330f, 110f));

        CreateIcon("HealthIcon", group.transform, new Vector2(28f, -24f), new Color(0.44f, 0.86f, 0.72f, 0.95f), heartSprite);
        healthSlider = CreateBar("HealthBar", group.transform, new Vector2(128f, -24f), new Vector2(210f, 20f), new Color(0.42f, 0.86f, 0.72f, 0.95f), roundedSprite);
        healthText = CreateText("HealthText", group.transform, new Vector2(286f, -24f), new Vector2(92f, 30f), "0/0", 22, TextAlignmentOptions.MidlineLeft, new Color(0.2f, 0.38f, 0.39f, 1f));

        CreateIcon("ChargeIcon", group.transform, new Vector2(28f, -74f), new Color(0.33f, 0.68f, 0.82f, 0.95f), null);
        chargeSlider = CreateBar("ChargeBar", group.transform, new Vector2(128f, -74f), new Vector2(210f, 20f), new Color(0.30f, 0.67f, 0.78f, 0.95f), roundedSprite);
        CreateText("ChargeLabel", group.transform, new Vector2(286f, -74f), new Vector2(92f, 30f), "Energy", 18, TextAlignmentOptions.MidlineLeft, new Color(0.24f, 0.44f, 0.48f, 0.75f));
    }

    private static TMP_Text CreateTopCenterTimer(Transform parent)
    {
        return CreateText(
            "TopCenterTimer",
            parent,
            new Vector2(0f, -52f),
            new Vector2(220f, 62f),
            "00:00",
            48,
            TextAlignmentOptions.Center,
            new Color(1f, 1f, 1f, 0.96f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f));
    }

    private static void CreateTopRightBrand(Transform parent)
    {
        CreateText(
            "TopRightBrand",
            parent,
            new Vector2(-36f, -28f),
            new Vector2(260f, 48f),
            "GoGoGhost",
            30,
            TextAlignmentOptions.MidlineRight,
            new Color(0.14f, 0.31f, 0.32f, 0.95f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f));
    }

    private static TMP_Text CreateBottomLeftKills(Transform parent, Sprite roundedSprite)
    {
        GameObject panel = CreateRectObject(
            "BottomLeftKills",
            parent,
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(0f, 0f),
            new Vector2(34f, 28f),
            new Vector2(170f, 54f));
        AddImage(panel, new Color(0.78f, 0.83f, 0.84f, 0.35f), roundedSprite, Image.Type.Sliced);
        CreateIcon("KillIcon", panel.transform, new Vector2(29f, 27f), new Color(0.75f, 0.82f, 0.84f, 0.9f), null, new Vector2(42f, 42f));
        return CreateText("KillText", panel.transform, new Vector2(104f, 27f), new Vector2(105f, 34f), "Kills 0", 24, TextAlignmentOptions.MidlineLeft, Color.white);
    }

    private static void CreateBottomCenterLevel(Transform parent, out Slider experienceSlider, out TMP_Text levelText)
    {
        GameObject group = CreateRectObject(
            "BottomCenterLevel",
            parent,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 32f),
            new Vector2(540f, 64f));

        levelText = CreateText("LevelText", group.transform, new Vector2(0f, 42f), new Vector2(140f, 30f), "Lv.1", 24, TextAlignmentOptions.Center, new Color(0.23f, 0.43f, 0.44f, 1f));
        experienceSlider = CreateBar("ExperienceBar", group.transform, new Vector2(0f, 16f), new Vector2(420f, 12f), new Color(0.42f, 0.86f, 0.72f, 0.95f), GetOrCreateRoundedRectSprite(), new Vector2(0.5f, 0f));
    }

    private static void CreateBottomRightWeapon(Transform parent, Sprite roundedSprite, out TMP_Text ammoText, out Image[] ammoPips)
    {
        GameObject panel = CreateRectObject(
            "BottomRightWeapon",
            parent,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-30f, 28f),
            new Vector2(172f, 96f));
        AddImage(panel, new Color(0.56f, 0.62f, 0.63f, 0.45f), roundedSprite, Image.Type.Sliced);
        CreateText("WeaponIconPlaceholder", panel.transform, new Vector2(68f, 56f), new Vector2(102f, 52f), "WPN", 22, TextAlignmentOptions.Center, new Color(0.13f, 0.31f, 0.33f, 0.8f));
        ammoText = CreateText("AmmoText", panel.transform, new Vector2(122f, 30f), new Vector2(78f, 34f), "0/0", 28, TextAlignmentOptions.MidlineRight, Color.white);

        ammoPips = new Image[5];
        for (int i = 0; i < ammoPips.Length; i++)
        {
            GameObject pip = CreateRectObject(
                $"AmmoPip_{i + 1:00}",
                panel.transform,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0.5f, 0.5f),
                new Vector2(24f + i * 14f, 18f),
                new Vector2(7f, 24f));
            ammoPips[i] = AddImage(pip, new Color(0.95f, 1f, 1f, 0.9f), roundedSprite, Image.Type.Sliced);
        }
    }

    private static void CreateCardBar(Transform parent, Sprite roundedSprite)
    {
        GameObject group = CreateRectObject(
            "BottomRightCards",
            parent,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-220f, 30f),
            new Vector2(410f, 92f));

        string[] labels = { "ATK", "ORB", "HP", "GHO" };
        for (int i = 0; i < labels.Length; i++)
        {
            GameObject card = CreateRectObject(
                $"CardSlot_{i + 1:00}",
                group.transform,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(i * 98f, 0f),
                new Vector2(78f, 92f));
            AddImage(card, new Color(1f, 1f, 1f, 0.72f), roundedSprite, Image.Type.Sliced);
            CreateText("Icon", card.transform, new Vector2(39f, 52f), new Vector2(64f, 42f), labels[i], 20, TextAlignmentOptions.Center, new Color(0.25f, 0.58f, 0.54f, 0.9f));
            for (int pipIndex = 0; pipIndex < 4; pipIndex++)
            {
                GameObject pip = CreateRectObject(
                    $"RankPip_{pipIndex + 1:00}",
                    card.transform,
                    new Vector2(0f, 0f),
                    new Vector2(0f, 0f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(23f + pipIndex * 11f, 14f),
                    new Vector2(6f, 6f));
                AddImage(pip, new Color(0.42f, 0.76f, 0.69f, pipIndex < 2 ? 0.95f : 0.35f), roundedSprite, Image.Type.Sliced);
            }
        }
    }

    private static void CreateCenterCrosshair(Transform parent, Sprite crosshairSprite)
    {
        GameObject crosshair = CreateRectObject(
            "CenterCrosshair",
            parent,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(40f, 40f));
        Image image = AddImage(crosshair, new Color(1f, 1f, 1f, 0.55f), crosshairSprite, Image.Type.Simple);
        image.preserveAspect = true;
    }

    private static GameObject CreateRectObject(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
        rectTransform.SetParent(parent, false);
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.pivot = pivot;
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = sizeDelta;
        return gameObject;
    }

    private static Image AddImage(GameObject gameObject, Color color, Sprite sprite, Image.Type imageType)
    {
        CanvasRenderer canvasRenderer = gameObject.GetComponent<CanvasRenderer>();
        if (canvasRenderer == null)
        {
            gameObject.AddComponent<CanvasRenderer>();
        }

        Image image = gameObject.GetComponent<Image>();
        if (image == null)
        {
            image = gameObject.AddComponent<Image>();
        }

        image.sprite = sprite;
        image.type = imageType;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void CreateIcon(
        string name,
        Transform parent,
        Vector2 anchoredPosition,
        Color color,
        Sprite sprite,
        Vector2? size = null)
    {
        GameObject icon = CreateRectObject(
            name,
            parent,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0.5f, 0.5f),
            anchoredPosition,
            size ?? new Vector2(42f, 42f));
        Image image = AddImage(icon, color, sprite, Image.Type.Simple);
        image.preserveAspect = true;
    }

    private static Slider CreateBar(
        string name,
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        Color fillColor,
        Sprite roundedSprite,
        Vector2? pivot = null)
    {
        Vector2 resolvedPivot = pivot ?? new Vector2(0f, 0.5f);
        GameObject sliderObject = CreateRectObject(
            name,
            parent,
            resolvedPivot,
            resolvedPivot,
            resolvedPivot,
            anchoredPosition,
            size);
        Slider slider = sliderObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.65f;
        slider.interactable = false;

        AddImage(sliderObject, new Color(1f, 1f, 1f, 0.22f), roundedSprite, Image.Type.Sliced);
        GameObject fillObject = CreateRectObject("Fill", sliderObject.transform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        Image fillImage = AddImage(fillObject, fillColor, roundedSprite, Image.Type.Sliced);
        slider.fillRect = fillObject.GetComponent<RectTransform>();
        slider.targetGraphic = fillImage;
        return slider;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        string text,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color,
        Vector2? anchorMin = null,
        Vector2? anchorMax = null,
        Vector2? pivot = null)
    {
        Vector2 resolvedAnchorMin = anchorMin ?? new Vector2(0f, 1f);
        Vector2 resolvedAnchorMax = anchorMax ?? new Vector2(0f, 1f);
        Vector2 resolvedPivot = pivot ?? new Vector2(0.5f, 0.5f);
        GameObject textObject = CreateRectObject(name, parent, resolvedAnchorMin, resolvedAnchorMax, resolvedPivot, anchoredPosition, size);
        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private static void SetObjectReference(Object target, string propertyName, Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
        {
            return;
        }

        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObjectArray(Object target, string propertyName, Object[] values)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null || !property.isArray)
        {
            return;
        }

        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Scene LoadTestScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path == TestScenePath)
        {
            return activeScene;
        }

        return EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
    }

    private static PlayerPanel GetOrCreatePlayerPanel()
    {
        PlayerPanel existingPanel = Resources.FindObjectsOfTypeAll<PlayerPanel>()
            .FirstOrDefault(IsTestSceneObject);
        if (existingPanel != null)
        {
            return existingPanel;
        }

        GameObject panelObject = FindTestSceneGameObject(PlayerPanelObjectName);
        if (panelObject == null)
        {
            panelObject = PlayerHudObjectNames
                .Select(FindTestSceneGameObject)
                .FirstOrDefault(hudObject => hudObject != null);

            if (panelObject != null)
            {
                panelObject.name = PlayerPanelObjectName;
            }
        }

        if (panelObject == null)
        {
            throw new MissingReferenceException($"{PlayerPanelObjectName} or PlayerHUD was not found in {TestScenePath}.");
        }

        PlayerPanel panel = panelObject.GetComponent<PlayerPanel>();
        if (panel == null)
        {
            panel = panelObject.AddComponent<PlayerPanel>();
        }

        return panel;
    }

    private static void MovePlayerHudIntoPanel(PlayerPanel panel)
    {
        GameObject hudObject = PlayerHudObjectNames
            .Select(FindTestSceneGameObject)
            .FirstOrDefault(gameObject => gameObject != null && gameObject != panel.gameObject);

        if (hudObject == null || hudObject.transform.parent == panel.transform)
        {
            return;
        }

        hudObject.transform.SetParent(panel.transform, true);
        EditorUtility.SetDirty(hudObject);
    }

    private static GameObject FindTestSceneGameObject(string objectName)
    {
        return Resources.FindObjectsOfTypeAll<GameObject>()
            .FirstOrDefault(gameObject =>
                gameObject.name == objectName &&
                gameObject.scene.IsValid() &&
                gameObject.scene.path == TestScenePath);
    }

    private static bool IsTestSceneObject(Component component)
    {
        return component != null &&
            component.gameObject.scene.IsValid() &&
            component.gameObject.scene.path == TestScenePath;
    }

    private static bool IsSceneOrPrefabAsset(Component component)
    {
        if (component == null)
        {
            return false;
        }

        if (component.gameObject.scene.IsValid())
        {
            return component.gameObject.scene.path == TestScenePath;
        }

        return !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(component));
    }

    private static void AssignWeaponInfoToPrefabAssets(WeaponInfo handGunInfo, WeaponInfo staffInfo)
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab" });
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            foreach (WeaponBase weapon in contents.GetComponentsInChildren<WeaponBase>(true))
            {
                SetObjectReference(weapon, "weaponInfo", weapon is StaffWeapon ? staffInfo : handGunInfo);
                EditorUtility.SetDirty(weapon);
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }

            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static Transform GetOrCreateWeaponHudRoot(Transform battleHud)
    {
        Transform existing = battleHud.Find("WeaponHudRoot");
        if (existing != null)
        {
            return existing;
        }

        GameObject root = CreateRectObject(
            "WeaponHudRoot",
            battleHud,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-30f, 28f),
            new Vector2(172f, 96f));
        root.transform.SetAsLastSibling();
        return root.transform;
    }

    private static WeaponInfo CreateWeaponInfo(
        string path,
        string weaponName,
        WeaponKind weaponKind,
        Sprite icon,
        GameObject hudPrefab,
        float damage,
        FireMode fireMode,
        int cardSlotCount,
        int ammoCapacity,
        int ammoCost,
        float shotsPerSecond)
    {
        WeaponInfo info = AssetDatabase.LoadAssetAtPath<WeaponInfo>(path);
        if (info == null)
        {
            info = ScriptableObject.CreateInstance<WeaponInfo>();
            AssetDatabase.CreateAsset(info, path);
        }

        SerializedObject serializedObject = new SerializedObject(info);
        serializedObject.FindProperty("weaponName").stringValue = weaponName;
        serializedObject.FindProperty("weaponKind").enumValueIndex = (int)weaponKind;
        serializedObject.FindProperty("icon").objectReferenceValue = icon;
        serializedObject.FindProperty("hudPrefab").objectReferenceValue = hudPrefab;
        serializedObject.FindProperty("damage").floatValue = damage;
        serializedObject.FindProperty("fireMode").enumValueIndex = (int)fireMode;
        serializedObject.FindProperty("cardSlotCount").intValue = cardSlotCount;
        serializedObject.FindProperty("ammoCapacity").intValue = ammoCapacity;
        serializedObject.FindProperty("ammoCost").intValue = ammoCost;
        serializedObject.FindProperty("shotsPerSecond").floatValue = shotsPerSecond;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        return info;
    }

    private static GameObject CreateWeaponHudPrefab(string prefabPath, Sprite icon)
    {
        GameObject root = CreateRectObject(
            Path.GetFileNameWithoutExtension(prefabPath),
            null,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            Vector2.zero,
            new Vector2(172f, 96f));
        Sprite roundedSprite = GetOrCreateRoundedRectSprite();
        AddImage(root, new Color(0.56f, 0.62f, 0.63f, 0.45f), roundedSprite, Image.Type.Sliced);

        GameObject iconObject = CreateRectObject("WeaponIcon", root.transform, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(68f, 56f), new Vector2(96f, 58f));
        Image iconImage = AddImage(iconObject, Color.white, icon, Image.Type.Simple);
        iconImage.preserveAspect = true;

        TMP_Text prefabAmmoText = CreateText("AmmoText", root.transform, new Vector2(122f, 30f), new Vector2(78f, 34f), "0/0", 28, TextAlignmentOptions.MidlineRight, Color.white);
        Image[] prefabAmmoPips = new Image[5];
        for (int i = 0; i < prefabAmmoPips.Length; i++)
        {
            GameObject pip = CreateRectObject(
                $"AmmoPip_{i + 1:00}",
                root.transform,
                Vector2.zero,
                Vector2.zero,
                new Vector2(0.5f, 0.5f),
                new Vector2(24f + i * 14f, 18f),
                new Vector2(7f, 24f));
            prefabAmmoPips[i] = AddImage(pip, new Color(0.95f, 1f, 1f, 0.9f), roundedSprite, Image.Type.Sliced);
        }

        WeaponHudBinding binding = root.AddComponent<WeaponHudBinding>();
        SetObjectReference(binding, "weaponIcon", iconImage);
        SetObjectReference(binding, "ammoText", prefabAmmoText);
        SetObjectArray(binding, "ammoPips", prefabAmmoPips);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void EnsureFolder(string assetFolder)
    {
        string[] parts = assetFolder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }

    private static bool IsInsideRoundedRect(float x, float y, float width, float height, float radius)
    {
        float innerMinX = radius;
        float innerMaxX = width - radius;
        float innerMinY = radius;
        float innerMaxY = height - radius;

        if ((x >= innerMinX && x <= innerMaxX) || (y >= innerMinY && y <= innerMaxY))
        {
            return true;
        }

        float cornerX = x < innerMinX ? innerMinX : innerMaxX;
        float cornerY = y < innerMinY ? innerMinY : innerMaxY;
        Vector2 offset = new Vector2(x - cornerX, y - cornerY);
        return offset.sqrMagnitude <= radius * radius;
    }
}
