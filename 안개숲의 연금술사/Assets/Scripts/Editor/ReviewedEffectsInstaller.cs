using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ReviewedEffectsInstaller
{
    static T Field<T>(UnityEngine.Object obj,string name)where T:UnityEngine.Object=>new SerializedObject(obj).FindProperty(name).objectReferenceValue as T;
    static T Map<T>(GameObject oldRoot,GameObject newRoot,T original)where T:Component
        =>newRoot.transform.Find(AnimationUtility.CalculateTransformPath(original.transform,oldRoot.transform)).GetComponent<T>();
    [MenuItem("Tools/안개숲/수정표 설명과 제단 선택창 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        foreach(string guid in AssetDatabase.FindAssets("t:KeywordGlossary")){
            var asset=AssetDatabase.LoadAssetAtPath<KeywordGlossary>(AssetDatabase.GUIDToAssetPath(guid));asset.entries=KeywordGlossary.Defaults();EditorUtility.SetDirty(asset);
        }
        foreach(string guid in AssetDatabase.FindAssets("t:PotionVisualLibrary")){
            var asset=AssetDatabase.LoadAssetAtPath<PotionVisualLibrary>(AssetDatabase.GUIDToAssetPath(guid));
            foreach(var entry in asset.entries??Array.Empty<PotionVisualLibrary.Entry>())if(entry!=null)entry.potionName=ReviewedGameText.PotionName(entry.potionName);EditorUtility.SetDirty(asset);
        }
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");
        var e=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();var tea=Field<TeaBrewingUI>(e,"teaUI");
        var canvas=e.GetComponentInParent<Canvas>().rootCanvas;
        var ui=canvas.GetComponentInChildren<AltarOfferingUI>(true);
        if(ui==null){
            var root=new GameObject("AltarOfferingController",typeof(RectTransform),typeof(AltarOfferingUI));root.layer=5;root.transform.SetParent(canvas.transform,false);
            var rt=(RectTransform)root.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            ui=root.GetComponent<AltarOfferingUI>();ui.owner=e;
            ui.panel=UnityEngine.Object.Instantiate(tea.panel,root.transform);ui.panel.name="AltarOfferingPanel";
            ui.closeButton=Map(tea.panel,ui.panel,tea.closeButton);
            ui.rows=tea.rows.Select(old=>new TeaBrewingUI.Row{ingredient=old.ingredient,button=Map(tea.panel,ui.panel,old.button),icon=Map(tea.panel,ui.panel,old.icon),nameText=Map(tea.panel,ui.panel,old.nameText),effect=Map(tea.panel,ui.panel,old.effect)}).ToArray();
            var window=ui.closeButton.transform.parent;window.name="AltarOfferingWindow";
            window.Find("Title").GetComponent<TMP_Text>().text="제단에 바칠 재료 선택";
            window.Find("Guide").GetComponent<TMP_Text>().text="재료 1개를 바치면 아래 보상을 얻습니다.\n공격 가능한 조합은 남겨야 합니다.";
            foreach(var row in ui.rows)row.effect.text=AltarOfferings.RewardText(row.ingredient);
            ui.panel.SetActive(false);
        }
        var so=new SerializedObject(e);so.FindProperty("offeringUI").objectReferenceValue=ui;so.ApplyModifiedPropertiesWithoutUndo();
        foreach(var row in tea.rows.Concat(ui.rows)){row.effect.rectTransform.anchoredPosition=new Vector2(0,-44);row.effect.rectTransform.sizeDelta=new Vector2(344,80);row.effect.fontSize=21;}
        var tooltip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);
        foreach(var choice in canvas.GetComponentsInChildren<ExplorationChoiceUI>(true)){
            choice.detail.rectTransform.anchoredPosition=new Vector2(0,-44);choice.detail.rectTransform.sizeDelta=new Vector2(328,48);choice.detail.fontSize=20;
            var imageRow=(RectTransform)choice.costIcon.transform.parent.parent;imageRow.anchoredPosition=new Vector2(0,6);imageRow.sizeDelta=new Vector2(328,40);
            foreach(var icon in new[]{choice.costIcon,choice.rewardIcon,choice.secondIcon})((RectTransform)icon.transform.parent).sizeDelta=new Vector2(100,40);
            choice.choiceHint=choice.GetComponent<UIHoverHint>()??choice.gameObject.AddComponent<UIHoverHint>();choice.choiceHint.tooltip=tooltip;
            // A third icon can be needed for the abandoned bag's cost and two rewards.
            var group=choice.costIcon.transform.parent.parent.GetComponent<HorizontalLayoutGroup>();if(group!=null){group.spacing=4;group.childControlWidth=false;group.childForceExpandWidth=false;}
        }
        // Keep event paragraphs below the heading and above the choices; reward data is unchanged.
        var desc=Field<TMP_Text>(e,"siteDescription");desc.rectTransform.anchoredPosition=new Vector2(0,136);desc.rectTransform.sizeDelta=new Vector2(1120,176);desc.alignment=TextAlignmentOptions.Top;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        foreach(string name in new[]{"BattleTest","Exploration"}){
            scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            foreach(var rel in UnityEngine.Object.FindObjectsByType<RelicCollectionUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(rel.bonusText!=null){rel.bonusText.fontSize=20;rel.bonusText.rectTransform.sizeDelta=new Vector2(1280,56);rel.bonusText.rectTransform.anchoredPosition=new Vector2(0,316);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();Debug.Log("PASS REVIEW INSTALL: updated keywords and potion sprite names; editable altar selection stored in Canvas; existing B-layout retained");
    }
}
