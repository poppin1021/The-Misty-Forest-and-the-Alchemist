using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class UICorrectionsInstaller
{
    static T F<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object => new SerializedObject(o).FindProperty(n).objectReferenceValue as T;
    static void At(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
    static void Style(Image a,Image b){b.sprite=a.sprite;b.type=a.type;b.color=a.color;b.preserveAspect=a.preserveAspect;b.pixelsPerUnitMultiplier=a.pixelsPerUnitMultiplier;EditorUtility.SetDirty(b);}
    static void ButtonStyle(Button a,Button b){Style(a.image,b.image);b.transition=a.transition;b.colors=a.colors;b.spriteState=a.spriteState;EditorUtility.SetDirty(b);}
    [MenuItem("Tools/안개숲/원본 UI 및 레시피 조작 수정 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        const string recipePath="Assets/Prefabs/RecipeOption.prefab";
        var recipe=PrefabUtility.LoadPrefabContents(recipePath);
        var select=recipe.GetComponent<Button>()??recipe.AddComponent<Button>();select.targetGraphic=recipe.GetComponent<Image>();select.transition=Selectable.Transition.None;
        select.navigation=new Navigation{mode=Navigation.Mode.None};
        PrefabUtility.SaveAsPrefabAsset(recipe,recipePath);PrefabUtility.UnloadPrefabContents(recipe);
        foreach(string name in new[]{"Title","Prologue","Preparation","BattleTest","Exploration"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            foreach(var tip in UnityEngine.Object.FindObjectsByType<IngredientTooltipUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var side=F<RectTransform>(tip,"keywordWindow");if(side==null)continue;
                var heading=side.Find("KeywordHeading");if(heading!=null)heading.gameObject.SetActive(false);
                var viewport=F<ScrollRect>(tip,"keywordScroll").viewport;
                viewport.offsetMax=new Vector2(viewport.offsetMax.x,-20);
                F<TMP_Text>(tip,"ingredientDescription").richText=true;
            }
            if(name=="Title")
            {
                var ui=UnityEngine.Object.FindObjectsByType<DifficultySelectUI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
                foreach(var t in ui.GetComponentsInChildren<TMP_Text>(true))
                    if(new[]{"NormalDescription","HardDescription","HardLockText","DifficultyGuide"}.Contains(t.name))t.gameObject.SetActive(false);
                foreach(var t in ui.GetComponentsInChildren<TMP_Text>(true))
                    if(t.name=="NormalTitle"||t.name=="HardTitle"){At(t.transform,0,30,330,72);t.fontSize=38;}
            }
            if(name=="BattleTest")
            {
                var b=UnityEngine.Object.FindAnyObjectByType<BagController>();
                var anchor=UnityEngine.Object.FindAnyObjectByType<EnemyReadoutAnchorUI>();anchor.aboveHeadOffset=new Vector2(0,14);
                var ar=(RectTransform)anchor.transform;ar.anchorMin=ar.anchorMax=new Vector2(.5f,0);ar.pivot=new Vector2(.5f,.5f);
                var title=F<TMP_Text>(b,"enemyNameText");At(title.transform,0,58,570,32);title.fontSize=25;title.alignment=TextAlignmentOptions.Center;
                var intent=UnityEngine.Object.FindAnyObjectByType<EnemyIntentUI>();At(intent.transform,0,12,170,44);
                At(F<Image>(intent,"actionIcon").transform,-30,0,40,40);
                At(F<TMP_Text>(intent,"damageText").transform,34,0,82,36);
                if(intent.TryGetComponent<Image>(out var bg))bg.color=Color.clear;
                EditorUtility.SetDirty(anchor);
            }
            if(name=="Exploration")
            {
                var tea=UnityEngine.Object.FindObjectsByType<TeaBrewingUI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
                var altar=UnityEngine.Object.FindObjectsByType<AltarOfferingUI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
                Style(tea.closeButton.transform.parent.GetComponent<Image>(),altar.closeButton.transform.parent.GetComponent<Image>());
                ButtonStyle(tea.closeButton,altar.closeButton);
                for(int i=0;i<tea.rows.Length;i++)ButtonStyle(tea.rows[i].button,altar.rows[i].button);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio_Selected/Clips/Coin_566201.mp3");
        clip.LoadAudioData();var samples=new float[clip.samples*clip.channels];
        if(clip.GetData(samples,0)){int ix=Array.FindIndex(samples,s=>Math.Abs(s)>.01f);Debug.Log("COIN_ONSET_SECONDS="+(ix/(float)(clip.frequency*clip.channels))+" LENGTH="+clip.length);}
        AssetDatabase.SaveAssets();Debug.Log("PASS UI CORRECTIONS INSTALL: native Canvas layout, difficulty labels, keyword header and original altar styles");
    }
}
