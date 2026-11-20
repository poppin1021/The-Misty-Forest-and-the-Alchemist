using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EnemyTooltipInstaller
{
    [MenuItem("Tools/안개숲/적 행동과 상태이상 툴팁 연결")]
    public static void Install()
    {
        IngredientTooltipInstaller.Install();
        if (EditorSceneManager.GetActiveScene().path != "Assets/Scenes/BattleTest.unity") return;
        BagController battle = UnityEngine.Object.FindAnyObjectByType<BagController>();
        if (battle == null) throw new InvalidOperationException("BagController를 찾지 못했습니다.");
        SerializedObject controller = new SerializedObject(battle);
        IngredientTooltipUI tooltip = controller.FindProperty("ingredientTooltip").objectReferenceValue as IngredientTooltipUI;
        TMP_Text intent = controller.FindProperty("enemyIntentText").objectReferenceValue as TMP_Text;
        TMP_Text statuses = controller.FindProperty("enemyDebuffText").objectReferenceValue as TMP_Text;
        Connect(intent, EnemyTooltipTrigger.TooltipKind.Intent, battle, tooltip);
        Connect(statuses, EnemyTooltipTrigger.TooltipKind.StatusEffects, battle, tooltip);
        var scene = battle.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("씬 저장에 실패했습니다.");
        Debug.Log("PASS ENEMY TOOLTIP INSTALL: intent and status text linked to the shared Canvas tooltip");
    }

    private static void Connect(TMP_Text text, EnemyTooltipTrigger.TooltipKind kind,
        BagController battle, IngredientTooltipUI tooltip)
    {
        EnemyTooltipTrigger trigger = text.GetComponent<EnemyTooltipTrigger>();
        if (trigger == null) trigger = text.gameObject.AddComponent<EnemyTooltipTrigger>();
        SerializedObject data = new SerializedObject(trigger);
        data.FindProperty("kind").enumValueIndex = (int)kind;
        data.FindProperty("battle").objectReferenceValue = battle;
        data.FindProperty("tooltip").objectReferenceValue = tooltip;
        data.FindProperty("sourceText").objectReferenceValue = text;
        data.ApplyModifiedPropertiesWithoutUndo();
        text.raycastTarget = true;
        EditorUtility.SetDirty(text);
    }
}
