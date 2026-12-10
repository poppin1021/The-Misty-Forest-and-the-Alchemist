using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PlayflowInstaller
{
    static T F<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>new SerializedObject(o).FindProperty(n).objectReferenceValue as T;
    static void Link(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static void At(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
    static GameObject Root(string name,Transform parent){var g=new GameObject(name,typeof(RectTransform));g.layer=5;g.transform.SetParent(parent,false);return g;}
    static Button Button(string name,Transform parent,Image source,TMP_FontAsset font,string label,float x,float y,float w,float h)
    {
        var go=Root(name,parent);At(go.transform,x,y,w,h);var im=go.AddComponent<Image>();im.sprite=source.sprite;im.type=source.type;im.color=source.color;im.pixelsPerUnitMultiplier=source.pixelsPerUnitMultiplier;
        var b=go.AddComponent<Button>();b.targetGraphic=im;b.navigation=new Navigation{mode=Navigation.Mode.None};go.AddComponent<GameButtonSound>();
        var text=Root("Label",go.transform).AddComponent<TextMeshProUGUI>();text.font=font;text.text=label;text.fontSize=23;text.color=new Color32(235,225,203,255);text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;At(text.transform,0,0,w-12,h-6);return b;
    }
    static void Guide(TutorialGuideUI guide)
    {
        var so=new SerializedObject(guide);so.FindProperty("focusColor").colorValue=new Color32(60,160,255,255);so.ApplyModifiedPropertiesWithoutUndo();
        var frame=F<RectTransform>(guide,"focusFrame");
        foreach(var image in frame.GetComponentsInChildren<Image>(true)){image.enabled=false;image.raycastTarget=false;}
        foreach(var outline in frame.GetComponentsInChildren<Outline>(true))outline.enabled=false;
        for(int i=0;i<4;i++){
            string name=new[]{"BlueTop","BlueBottom","BlueLeft","BlueRight"}[i];var edge=frame.Find(name);if(edge==null)edge=Root(name,frame).transform;
            var image=edge.GetComponent<Image>()??edge.gameObject.AddComponent<Image>();image.enabled=true;image.sprite=null;image.color=new Color32(60,160,255,255);image.raycastTarget=false;
            var r=(RectTransform)edge;
            if(i<2){r.anchorMin=new Vector2(0,i==0?1:0);r.anchorMax=new Vector2(1,i==0?1:0);r.pivot=new Vector2(.5f,i==0?1:0);r.sizeDelta=new Vector2(0,4);}
            else{r.anchorMin=new Vector2(i==2?0:1,0);r.anchorMax=new Vector2(i==2?0:1,1);r.pivot=new Vector2(i==2?0:1,.5f);r.sizeDelta=new Vector2(4,0);}r.anchoredPosition=Vector2.zero;
        }
        var rootImage=guide.GetComponent<Image>();if(rootImage!=null)rootImage.raycastTarget=false;
        var dims=new SerializedObject(guide).FindProperty("dimPanels");for(int i=0;i<dims.arraySize;i++){var dim=dims.GetArrayElementAtIndex(i).objectReferenceValue as Image;if(dim!=null)dim.raycastTarget=false;}
        EditorUtility.SetDirty(guide);
    }
    [MenuItem("Tools/안개숲/튜토리얼 나침반 화면 정리")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        const string prefab="Assets/Prefabs/IngredientSelectionCard.prefab";var root=PrefabUtility.LoadPrefabContents(prefab);var card=root.GetComponent<IngredientSelectionCardUI>();
        root.GetComponent<Image>().raycastTarget=true;F<Image>(card,"ingredientIcon").raycastTarget=true;
        var plus=F<Button>(card,"plusButton");var glow=plus.GetComponent<Outline>()??plus.gameObject.AddComponent<Outline>();glow.effectDistance=new Vector2(4,-4);glow.effectColor=new Color(.55f,1,.2f,1);glow.enabled=false;Link(card,"tutorialGlow",glow);
        PrefabUtility.SaveAsPrefabAsset(root,prefab);PrefabUtility.UnloadPrefabContents(root);
        foreach(string name in new[]{"Preparation","BattleTest"}){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            foreach(var guide in UnityEngine.Object.FindObjectsByType<TutorialGuideUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))Guide(guide);
            var canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c=>c.isRootCanvas);var tooltip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);
            if(name=="Preparation")Link(UnityEngine.Object.FindAnyObjectByType<PreparationController>(),"ingredientTooltip",tooltip);
            else{
                var b=UnityEngine.Object.FindAnyObjectByType<BagController>();var hud=canvas.GetComponentInChildren<BattleHudUI>(true);F<CanvasGroup>(hud,"progress").gameObject.SetActive(false);
                var catalysts=canvas.GetComponentInChildren<CatalystBattleUI>(true);var r=(RectTransform)catalysts.transform;r.anchoredPosition=new Vector2(r.anchoredPosition.x,-42);
                var choice=canvas.GetComponentInChildren<TokenChoiceUI>(true)??TokenChoiceUI.Create(canvas.transform,F<TMP_Text>(b,"playerStatusText").font);
                foreach(var slot in choice.slots){var hint=slot.button.GetComponent<UIHoverHint>()??slot.button.gameObject.AddComponent<UIHoverHint>();hint.tooltip=tooltip;hint.title=IngredientCatalog.DisplayName(slot.ingredient);hint.category="재료";hint.description=IngredientCatalog.Description(slot.ingredient);}
                var controls=canvas.GetComponentInChildren<CompassChoiceControlsUI>(true);
                if(controls==null){
                    var go=Root("CompassChoiceControls",canvas.transform);var cr=(RectTransform)go.transform;cr.anchorMin=Vector2.zero;cr.anchorMax=Vector2.one;cr.offsetMin=cr.offsetMax=Vector2.zero;
                    controls=go.AddComponent<CompassChoiceControlsUI>();controls.battle=b;controls.endTurnButton=canvas.GetComponentsInChildren<Button>(true).Single(x=>x.name=="EndTurnButton");
                    var source=F<Button>(b,"craftButton").image;var font=F<TMP_Text>(b,"playerStatusText").font;
                    controls.openButton=Button("ReopenCompass",go.transform,source,font,"나침반 · 재료 선택",-128,-184,310,48);controls.openButton.gameObject.SetActive(false);
                    var window=choice.titleText.transform.parent;var size=((RectTransform)window).sizeDelta;
                    controls.closeButton=Button("CloseCompass",window,source,font,"닫기",size.x*.5f-72,size.y*.5f-40,110,46);controls.closeButton.gameObject.SetActive(false);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();Debug.Log("PASS PLAYFLOW INSTALL: blue tutorial borders, hoverable material icons and green plus glow; progress bar removed; native compass controls and lowered catalyst slots");
    }
}
