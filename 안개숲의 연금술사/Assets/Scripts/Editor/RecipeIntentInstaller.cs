using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 배치와 이미지 연결은 씬/프리팹에 저장하므로 Canvas에서 직접 수정할 수 있다.
public static class RecipeIntentInstaller
{
    [MenuItem("Tools/안개숲/물약 후보와 합성 행동 아이콘 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        const string path="Assets/Prefabs/RecipeOption.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var icon=prefab.transform.Find("PotionIcon")??prefab.transform.Find("IngredientIcon");
            if(icon==null)throw new Exception("조합 후보의 물약 Image를 찾지 못했습니다.");
            icon.name="PotionIcon";
            var image=icon.GetComponent<Image>();image.preserveAspect=true;image.raycastTarget=false;
            var rootImage=prefab.GetComponent<Image>();rootImage.color=Color.clear;rootImage.raycastTarget=true;
            var data=new SerializedObject(prefab.GetComponent<RecipeOptionUI>());
            data.FindProperty("potionIcon").objectReferenceValue=image;data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var ui=UnityEngine.Object.FindAnyObjectByType<EnemyIntentUI>();var fields=new SerializedObject(ui);
        var primary=(Image)fields.FindProperty("actionIcon").objectReferenceValue;
        var mark=primary.transform.Find("CombinedEffectMark");
        if(mark==null)
        {
            var go=new GameObject("CombinedEffectMark",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=5;go.transform.SetParent(primary.transform,false);mark=go.transform;
        }
        var r=mark as RectTransform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(9,-9);r.sizeDelta=new Vector2(24,24);r.localScale=Vector3.one;
        var badge=mark.GetComponent<Image>();badge.color=Color.white;badge.preserveAspect=true;badge.raycastTarget=false;
        var outline=mark.GetComponent<Outline>()??mark.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(16,24,28,230);outline.effectDistance=new Vector2(.8f,-.8f);
        mark.gameObject.SetActive(false);
        fields.FindProperty("combinedEffectMark").objectReferenceValue=badge;
        var old=(GameObject)fields.FindProperty("secondaryRoot").objectReferenceValue;if(old!=null)old.SetActive(false);
        fields.ApplyModifiedPropertiesWithoutUndo();
        var rect=ui.transform as RectTransform;rect.sizeDelta=new Vector2(110,86);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("PASS RECIPE INTENT INSTALL: PotionIcon prefab hit target and Canvas composite mark wired; old separate effect group hidden");
    }
}
