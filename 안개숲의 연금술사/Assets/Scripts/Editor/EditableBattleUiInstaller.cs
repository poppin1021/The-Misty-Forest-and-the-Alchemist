using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 편집 가능한 UI를 씬에 처음 배치하고 연결한다.
public static class EditableBattleUiInstaller
{
    private const string ScenePath = "Assets/Scenes/BattleTest.unity";

    [MenuItem("Tools/안개숲/상단 UI와 턴 UI를 Canvas에 배치")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("재생을 중지한 뒤 실행해주세요.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath);
        }
        BagController battle = UnityEngine.Object.FindAnyObjectByType<BagController>();
        if (battle == null) throw new InvalidOperationException("BattleTest의 BagController를 찾지 못했습니다.");
        Canvas canvas = Read<Transform>(battle, "handArea").GetComponentInParent<Canvas>().rootCanvas;
        PauseMenuController pauseMenu = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();
        TMP_FontAsset font = Read<TMP_Text>(battle, "playerStatusText").font;
        BattleHudUI hud = canvas.GetComponentInChildren<BattleHudUI>(true);
        if (hud == null) hud = new HudBuilder(battle, pauseMenu, font).Create(canvas.transform);
        TurnBannerUI turn = canvas.GetComponentInChildren<TurnBannerUI>(true);
        if (turn == null) turn = BuildTurn(canvas.transform, font, hud.TurnText);
        SerializedObject controller = new SerializedObject(battle);
        controller.FindProperty("battleHud").objectReferenceValue = hud;
        controller.FindProperty("turnBanner").objectReferenceValue = turn;
        controller.ApplyModifiedPropertiesWithoutUndo();
        if (pauseMenu != null)
        {
            Button settings = Read<Button>(hud, "settingsButton");
            SerializedObject pause = new SerializedObject(pauseMenu);
            Button previous = pause.FindProperty("pauseButton").objectReferenceValue as Button;
            if (previous != null && previous != settings) previous.gameObject.SetActive(false);
            pause.FindProperty("pauseButton").objectReferenceValue = settings;
            pause.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("씬 저장에 실패했습니다.");
        AssetDatabase.SaveAssets();
        Debug.Log("PASS EDITABLE UI: BattleHud and TurnPresentation saved in BattleTest Canvas");
        Selection.activeGameObject = hud.gameObject;
    }

    private static T Read<T>(object target, string field)
    {
        return (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static void Connect(SerializedObject target, string field, UnityEngine.Object value)
    {
        target.FindProperty(field).objectReferenceValue = value;
    }

    private sealed class HudBuilder
    {
        private static readonly Color BarColor = new Color32(22, 29, 36, 245);
        private static readonly Color PanelColor = new Color32(29, 37, 44, 255);
        private static readonly Color Gold = new Color32(220, 188, 128, 255);
        private static readonly Color Ink = new Color32(246, 240, 223, 255);
        private static readonly Color Muted = new Color32(196, 201, 199, 255);
        private readonly BagController battle;
        private readonly PauseMenuController pauseMenu;
        private readonly TMP_FontAsset font;
        private readonly string area;
        private BattleHudUI hud;
        private Transform transform => hud.transform;
        private TMP_Text healthText, locationText, currentTurnText, pouchCountText;
        private TMP_Text progressText, modalTitle, mapLocationText, codexText, basicTab, additiveTab;
        private CanvasGroup progress;
        private Button mapButton, pouchButton, codexButton, settingsButton, closeButton;
        private RectTransform modal, mapPage, pouchPage, codexPage;
        private ScrollRect codexScroll;

        public HudBuilder(BagController battle, PauseMenuController pauseMenu, TMP_FontAsset font)
        {
            this.battle = battle;
            this.pauseMenu = pauseMenu;
            this.font = font;
            area = Read<string>(battle, "battleAreaName");
        }

        public BattleHudUI Create(Transform parent)
        {
            RectTransform root = Rect("BattleHud", parent);
            Place(root, 0f, 0f, 1f, 1f, Vector2.zero, Vector2.zero);
            hud = root.gameObject.AddComponent<BattleHudUI>();
            Sprite portrait = Read<RectTransform>(battle, "playerTarget").GetComponent<Image>().sprite;
            Build(portrait);
            SerializedObject data = new SerializedObject(hud);
            Connect(data, "healthText", healthText);
            Connect(data, "locationText", locationText);
            Connect(data, "currentTurnText", currentTurnText);
            Connect(data, "pouchCountText", pouchCountText);
            Connect(data, "mapButton", mapButton);
            Connect(data, "pouchButton", pouchButton);
            Connect(data, "codexButton", codexButton);
            Connect(data, "settingsButton", settingsButton);
            Connect(data, "progress", progress);
            Connect(data, "progressText", progressText);
            Connect(data, "modal", modal);
            Connect(data, "modalTitle", modalTitle);
            Connect(data, "closeButton", closeButton);
            Connect(data, "mapPage", mapPage);
            Connect(data, "mapLocationText", mapLocationText);
            Connect(data, "pouchPage", pouchPage);
            Connect(data, "codexPage", codexPage);
            Connect(data, "codexScroll", codexScroll);
            Connect(data, "codexText", codexText);
            Connect(data, "basicTab", basicTab);
            Connect(data, "additiveTab", additiveTab);
            data.ApplyModifiedPropertiesWithoutUndo();
            return hud;
        }

        private void Build(Sprite portrait)
        {
            Image bar = Panel("TopBar", transform, BarColor);
            Place(bar.rectTransform, 0f, 1f, 1f, 1f, new Vector2(0, -66), Vector2.zero);
            Image line = Panel("GoldRule", bar.transform, Gold);
            Place(line.rectTransform, 0f, 0f, 1f, 0f, Vector2.zero, new Vector2(0, 2));
    
            Image portraitImage = Panel("Portrait", bar.transform, Color.white);
            portraitImage.sprite = portrait;
            portraitImage.enabled = portrait != null;
            portraitImage.preserveAspect = true;
            Place(portraitImage.rectTransform, 0f, 0f, 0f, 1f, new Vector2(20, 7), new Vector2(66, -7));
            healthText = Label("PlayerStatus", bar.transform, $"연금술사    체력 {Read<int>(battle, "playerHP")} / {Read<int>(battle, "playerMaxHP")}    방어도 0", 26, Ink, TextAlignmentOptions.Left);
            Place(healthText.rectTransform, 0f, 0f, .30f, 1f, new Vector2(76, 4), new Vector2(-8, -4));
    
            locationText = Label("CurrentArea", bar.transform, area, 24, Gold);
            Place(locationText.rectTransform, .30f, 0f, .465f, 1f, new Vector2(6, 4), new Vector2(-4, -4));
            currentTurnText = Label("CurrentTurn", bar.transform, "1턴  ·  플레이어의 턴", 24, Ink);
            Place(currentTurnText.rectTransform, .465f, 0f, .62f, 1f, new Vector2(4, 4), new Vector2(-6, -4));
    
            mapButton = MenuButton(bar.transform, "지도", .62f, .702f, hud.OpenMap, out _);
            pouchButton = MenuButton(bar.transform, "주머니", .702f, .812f, hud.OpenPouch, out pouchCountText);
            pouchCountText.text = $"주머니 {Read<string[]>(battle, "bagTokens").Length}";
            codexButton = MenuButton(bar.transform, "도감", .812f, .902f, hud.OpenCodex, out _);
            settingsButton = MenuButton(bar.transform, "설정", .902f, 1f, pauseMenu == null ? null : pauseMenu.OpenPauseMenu, out _);
    
            Image relicPlate = Panel("Relics", transform, BarColor);
            Place(relicPlate.rectTransform, 0f, 1f, .30f, 1f, new Vector2(20, -111), new Vector2(-8, -73));
            TMP_Text relicText = Label("RelicStatus", relicPlate.transform, "유물 없음", 21, Muted, TextAlignmentOptions.Left);
            Place(relicText.rectTransform, 0f, 0f, 1f, 1f, new Vector2(14, 2), new Vector2(-14, -2));
    
            Image progressPlate = Panel("BattleProgress", transform, BarColor);
            Place(progressPlate.rectTransform, .31f, 1f, .69f, 1f, new Vector2(0, -125), new Vector2(0, -76));
            progress = progressPlate.gameObject.AddComponent<CanvasGroup>();
            progress.interactable = false;
            progress.blocksRaycasts = false;
            progressText = Label("ProgressText", progressPlate.transform, "전투 진행 안내", 25, Ink);
            Place(progressText.rectTransform, 0f, 0f, 1f, 1f, new Vector2(14, 2), new Vector2(-14, -2));
            progress.alpha = 1f;
            BuildModal();
        }

        private void BuildModal()
        {
            Image shade = Panel("MenuOverlay", transform, new Color32(3, 8, 11, 208));
            shade.raycastTarget = true;
            modal = shade.rectTransform;
            Place(modal, 0f, 0f, 1f, 1f, Vector2.zero, Vector2.zero);
            Image window = Panel("MenuWindow", modal, PanelColor);
            Place(window.rectTransform, .15f, .13f, .85f, .87f, Vector2.zero, Vector2.zero);
            Image rule = Panel("WindowRule", window.transform, Gold);
            Place(rule.rectTransform, 0f, 1f, 1f, 1f, new Vector2(0, -3), Vector2.zero);
            modalTitle = Label("MenuTitle", window.transform, "지도", 38, Gold, TextAlignmentOptions.Left);
            Place(modalTitle.rectTransform, 0f, 1f, 1f, 1f, new Vector2(34, -81), new Vector2(-178, -14));
            closeButton = ButtonWithLabel(window.transform, "닫기", hud.ClosePanel, out _);
            Place((RectTransform)closeButton.transform, 1f, 1f, 1f, 1f, new Vector2(-152, -70), new Vector2(-26, -19));
    
            mapPage = Rect("MapPage", window.transform);
            Place(mapPage, 0f, 0f, 1f, 1f, new Vector2(34, 32), new Vector2(-34, -95));
            Image locationCard = Panel("MapLocation", mapPage, BarColor);
            Place(locationCard.rectTransform, .18f, .30f, .82f, .70f, Vector2.zero, Vector2.zero);
            mapLocationText = Label("LocationMarker", locationCard.transform, "현재 위치\n" + area, 40, Ink);
            Place(mapLocationText.rectTransform, 0f, 0f, 1f, 1f, new Vector2(15, 8), new Vector2(-15, -8));
    
            pouchPage = Rect("PouchPage", window.transform);
            Place(pouchPage, 0f, 0f, 1f, 1f, new Vector2(34, 28), new Vector2(-34, -95));
    
            codexPage = Rect("CodexPage", window.transform);
            Place(codexPage, 0f, 0f, 1f, 1f, new Vector2(34, 28), new Vector2(-34, -95));
            Button basic = ButtonWithLabel(codexPage, "기본 조합", hud.ShowBasicRecipes, out basicTab);
            Place((RectTransform)basic.transform, 0f, 1f, 0f, 1f, new Vector2(0, -52), new Vector2(210, 0));
            Button additive = ButtonWithLabel(codexPage, "첨가제 조합", hud.ShowAdditiveRecipes, out additiveTab);
            Place((RectTransform)additive.transform, 0f, 1f, 0f, 1f, new Vector2(226, -52), new Vector2(450, 0));
    
            Image scrollPlate = Panel("RecipeScroll", codexPage, BarColor);
            scrollPlate.raycastTarget = true;
            Place(scrollPlate.rectTransform, 0f, 0f, 1f, 1f, Vector2.zero, new Vector2(0, -68));
            codexScroll = scrollPlate.gameObject.AddComponent<ScrollRect>();
            RectTransform viewport = Rect("Viewport", scrollPlate.transform);
            viewport.gameObject.AddComponent<RectMask2D>();
            Place(viewport, 0f, 0f, 1f, 1f, new Vector2(26, 12), new Vector2(-26, -12));
            codexText = Label("Recipes", viewport, "", 26, Ink, TextAlignmentOptions.TopLeft);
            codexText.enableAutoSizing = false;
            codexText.textWrappingMode = TextWrappingModes.Normal;
            RectTransform content = codexText.rectTransform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            codexScroll.viewport = viewport;
            codexScroll.content = content;
            codexScroll.horizontal = false;
            codexScroll.movementType = ScrollRect.MovementType.Clamped;
            codexScroll.scrollSensitivity = 42f;
            Image track = Panel("ScrollTrack", scrollPlate.transform, PanelColor);
            track.raycastTarget = true;
            Place(track.rectTransform, 1f, 0f, 1f, 1f, new Vector2(-18, 12), new Vector2(-7, -12));
            Image thumb = Panel("ScrollThumb", track.transform, Gold);
            thumb.raycastTarget = true;
            Place(thumb.rectTransform, 0f, 0f, 1f, 1f, Vector2.zero, Vector2.zero);
            Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = thumb.rectTransform;
            scrollbar.targetGraphic = thumb;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            codexScroll.verticalScrollbar = scrollbar;
            codexScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            BuildPouch();
            pouchPage.gameObject.SetActive(false);
            codexPage.gameObject.SetActive(false);
            modal.gameObject.SetActive(false);
        }

        private void BuildPouch()
        {
            TMP_Text empty = Label("EmptyPouch", pouchPage, "보유한 재료가 없습니다.", 28, Muted);
            Place(empty.rectTransform, 0f, 0f, 1f, 1f, Vector2.zero, Vector2.zero);
            empty.gameObject.SetActive(false);
            RectTransform grid = Rect("IngredientGrid", pouchPage);
            Place(grid, 0f, 0f, 1f, 1f, Vector2.zero, Vector2.zero);
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(400, 160);
            layout.spacing = new Vector2(12, 12);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;
            layout.childAlignment = TextAnchor.UpperCenter;
            SerializedObject data = new SerializedObject(hud);
            Connect(data, "emptyPouchMessage", empty.gameObject);
            SerializedProperty slots = data.FindProperty("pouchSlots");
            slots.arraySize = IngredientCatalog.AllIngredients.Length;
            string[] spriteFields = { "redBerrySprite", "armorLeafSprite", "healingFlowerSprite",
                "wiltedMushroomSprite", "windSeedSprite", "sleepPowderSprite", "snailSlimeSprite",
                "rottenStarThornSprite", "emberScaleSprite" };
            for (int i = 0; i < slots.arraySize; i++)
            {
                string ingredient = IngredientCatalog.AllIngredients[i];
                Image tile = Panel("Ingredient_" + ingredient, grid, BarColor);
                Image icon = Panel("IngredientIcon", tile.transform, Color.white);
                icon.sprite = Read<Sprite>(battle, spriteFields[i]);
                icon.preserveAspect = true;
                icon.enabled = icon.sprite != null;
                Place(icon.rectTransform, 0f, .14f, .30f, .86f, new Vector2(10, 0), new Vector2(-6, 0));
                TMP_Text name = Label("IngredientName", tile.transform, IngredientCatalog.DisplayName(ingredient),
                    29, Ink, TextAlignmentOptions.Left);
                Place(name.rectTransform, .33f, .43f, 1f, .90f, Vector2.zero, new Vector2(-10, 0));
                TMP_Text amount = Label("IngredientCount", tile.transform, "× 1", 25, Gold, TextAlignmentOptions.Left);
                Place(amount.rectTransform, .33f, .10f, 1f, .43f, Vector2.zero, new Vector2(-10, 0));
                SerializedProperty slot = slots.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("ingredient").stringValue = ingredient;
                slot.FindPropertyRelative("root").objectReferenceValue = tile.gameObject;
                slot.FindPropertyRelative("icon").objectReferenceValue = icon;
                slot.FindPropertyRelative("nameText").objectReferenceValue = name;
                slot.FindPropertyRelative("amountText").objectReferenceValue = amount;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    

        private Button MenuButton(Transform parent, string caption, float left, float right,
            UnityEngine.Events.UnityAction action, out TMP_Text label)
        {
            Button button = ButtonWithLabel(parent, caption, action, out label);
            Place((RectTransform)button.transform, left, 0f, right, 1f, new Vector2(4, 8), new Vector2(-6, -8));
            return button;
        }
    
        private Button ButtonWithLabel(Transform parent, string caption, UnityEngine.Events.UnityAction action,
            out TMP_Text label)
        {
            Image image = Panel(caption + "Button", parent, new Color32(65, 76, 85, 255));
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            label = Label("Label", image.transform, caption, 25, Ink);
            Place(label.rectTransform, 0f, 0f, 1f, 1f, new Vector2(5, 2), new Vector2(-5, -2));
            return button;
        }
    
        private TMP_Text Label(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            RectTransform rect = Rect(name, parent);
            TMP_Text label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontSizeMin = Mathf.Min(17f, size);
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }
    
        private static Image Panel(string name, Transform parent, Color color)
        {
            Image image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    
        private static RectTransform Rect(string name, Transform parent)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.layer = parent.gameObject.layer;
            item.transform.SetParent(parent, false);
            return (RectTransform)item.transform;
        }
    
        private static void Place(RectTransform rect, float left, float bottom, float right, float top,
            Vector2 minimumOffset, Vector2 maximumOffset)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = minimumOffset;
            rect.offsetMax = maximumOffset;
        }
    
    }

    private static TurnBannerUI BuildTurn(Transform parent, TMP_FontAsset font, TMP_Text currentTurn)
    {
        GameObject root = new GameObject("TurnPresentation", typeof(RectTransform));
        root.layer = parent.gameObject.layer;
        root.transform.SetParent(parent, false);
        Stretch(root.GetComponent<RectTransform>());
        TurnBannerUI turn = root.AddComponent<TurnBannerUI>();
        Transform transform = root.transform;
        GameObject overlay = new GameObject("TurnAnnouncement", typeof(RectTransform), typeof(CanvasGroup));
        overlay.layer = parent.gameObject.layer;
        overlay.transform.SetParent(transform, false);
        Stretch(overlay.GetComponent<RectTransform>());
        CanvasGroup announcement = overlay.GetComponent<CanvasGroup>();
        announcement.interactable = false;
        announcement.alpha = 1f;
        announcement.blocksRaycasts = false;

        Image shade = Panel("TurnInputBlocker", overlay.transform, new Color(0f, 0f, 0f, 0.08f));
        Stretch(shade.rectTransform);
        shade.raycastTarget = true;
        Image banner = Panel("TurnBanner", overlay.transform, new Color(0.05f, 0.08f, 0.12f, 0.92f));
        RectTransform bannerRect = banner.rectTransform;
        bannerRect.anchorMin = new Vector2(0f, 0.5f);
        bannerRect.anchorMax = new Vector2(1f, 0.5f);
        bannerRect.anchoredPosition = new Vector2(0f, 70f);
        bannerRect.sizeDelta = new Vector2(0f, 176f);

        Image topLine = Panel("TopLine", banner.transform, Color.white);
        SetLine(topLine.rectTransform, 1f);
        Image bottomLine = Panel("BottomLine", banner.transform, Color.white);
        SetLine(bottomLine.rectTransform, 0f);
        TMP_Text roundText = Label("RoundNumber", banner.transform, font, 27f);
        Center(roundText.rectTransform, 38f, new Vector2(1000f, 42f));
        TMP_Text ownerText = Label("TurnOwner", banner.transform, font, 46f);
        Center(ownerText.rectTransform, -20f, new Vector2(1100f, 74f));
        roundText.text = "1턴";
        ownerText.text = "플레이어의 턴";
        Color accent = new Color32(143, 214, 255, 255);
        ownerText.color = topLine.color = bottomLine.color = accent;
        SerializedObject data = new SerializedObject(turn);
        Connect(data, "currentTurnText", currentTurn);
        Connect(data, "roundText", roundText);
        Connect(data, "ownerText", ownerText);
        Connect(data, "announcement", announcement);
        Connect(data, "bannerRect", bannerRect);
        Connect(data, "topLine", topLine);
        Connect(data, "bottomLine", bottomLine);
        data.ApplyModifiedPropertiesWithoutUndo();
        overlay.SetActive(false);
        return turn;
    }

    private static Image Panel(string name, Transform parent, Color color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        item.layer = parent.gameObject.layer;
        item.transform.SetParent(parent, false);
        Image image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        item.layer = parent.gameObject.layer;
        item.transform.SetParent(parent, false);
        TMP_Text text = item.GetComponent<TMP_Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.92f, 0.94f, 0.97f, 1f);
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Center(RectTransform rect, float y, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = size;
    }

    private static void SetLine(RectTransform rect, float y)
    {
        rect.anchorMin = new Vector2(0f, y);
        rect.anchorMax = new Vector2(1f, y);
        rect.pivot = new Vector2(0.5f, y);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 3f);
    }
}
