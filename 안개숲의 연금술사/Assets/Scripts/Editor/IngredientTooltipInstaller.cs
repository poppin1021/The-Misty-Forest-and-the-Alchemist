using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 최초 배치 후에는 Canvas에서 설명창의 외형을 직접 편집한다.
public static class IngredientTooltipInstaller
{
    private const string ScenePath = "Assets/Scenes/BattleTest.unity";

    [MenuItem("Tools/안개숲/재료 설명창을 Canvas에 배치")]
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
        if (battle == null) throw new InvalidOperationException("BagController를 찾지 못했습니다.");
        SerializedObject controller = new SerializedObject(battle);
        Transform hand = controller.FindProperty("handArea").objectReferenceValue as Transform;
        Canvas canvas = hand.GetComponentInParent<Canvas>().rootCanvas;
        IngredientTooltipUI tooltip = canvas.GetComponentInChildren<IngredientTooltipUI>(true);
        if (tooltip == null)
        {
            TMP_Text status = controller.FindProperty("playerStatusText").objectReferenceValue as TMP_Text;
            tooltip = Build(canvas.transform, status.font);
        }
        controller.FindProperty("ingredientTooltip").objectReferenceValue = tooltip;
        controller.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("씬 저장에 실패했습니다.");
        Debug.Log("PASS TOOLTIP INSTALL: IngredientTooltip saved and linked in BattleTest Canvas");
        Selection.activeGameObject = tooltip.gameObject;
    }

    private static IngredientTooltipUI Build(Transform parent, TMP_FontAsset font)
    {
        RectTransform root = Rect("IngredientTooltip", parent);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.interactable = false;
        group.blocksRaycasts = false;
        IngredientTooltipUI tooltip = root.gameObject.AddComponent<IngredientTooltipUI>();

        RectTransform window = Rect("TooltipWindow", root);
        window.anchorMin = window.anchorMax = new Vector2(.5f, .5f);
        window.pivot = new Vector2(0f, 1f);
        window.anchoredPosition = new Vector2(40f, 120f);
        window.sizeDelta = new Vector2(440f, 240f);
        Image background = window.gameObject.AddComponent<Image>();
        background.color = new Color32(22, 29, 36, 250);
        background.raycastTarget = false;
        Outline outline = window.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(220, 188, 128, 255);
        outline.effectDistance = new Vector2(1f, -1f);

        VerticalLayoutGroup layout = window.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 16, 18);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = window.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text name = Text("IngredientName", window, font, "홍등열매", 28f, new Color32(220, 188, 128, 255));
        TMP_Text category = Text("IngredientCategory", window, font, "기본 재료", 18f, new Color32(184, 198, 204, 255));
        TMP_Text description = Text("IngredientDescription", window, font, IngredientCatalog.Description("홍등열매"),
            22f, new Color32(246, 240, 223, 255));

        SerializedObject data = new SerializedObject(tooltip);
        data.FindProperty("visibility").objectReferenceValue = group;
        data.FindProperty("window").objectReferenceValue = window;
        data.FindProperty("ingredientName").objectReferenceValue = name;
        data.FindProperty("ingredientCategory").objectReferenceValue = category;
        data.FindProperty("ingredientDescription").objectReferenceValue = description;
        data.ApplyModifiedPropertiesWithoutUndo();
        LayoutRebuilder.ForceRebuildLayoutImmediate(window);
        return tooltip;
    }

    private static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, string value, float size, Color color)
    {
        TMP_Text text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.layer = parent.gameObject.layer;
        item.transform.SetParent(parent, false);
        return (RectTransform)item.transform;
    }
}
