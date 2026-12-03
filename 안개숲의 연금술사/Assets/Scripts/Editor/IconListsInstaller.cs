using System;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class IconListsInstaller
{
    static TMP_FontAsset font;
    static Color Ivory=new Color32(232,225,207,255);
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static readonly string[] Fields={"redBerrySprite","armorLeafSprite","healingFlowerSprite","wiltedMushroomSprite","windSeedSprite","sleepPowderSprite","snailSlimeSprite","rottenStarThornSprite","emberScaleSprite"};
    [MenuItem("Tools/안개숲/도감과 가방을 이미지 목록으로 배치")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();var hud=UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();var canvas=hud.GetComponentInParent<Canvas>().rootCanvas;
        var tooltip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);
        var recipes=Recipes();Artwork(battle,recipes);Codex(hud,battle,tooltip,recipes);Bag(battle,tooltip);Turn(canvas.transform);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("PASS ICON LISTS INSTALL: editable codex and remaining-bag galleries, shared per-potion art asset, translucent turn band");
    }
    public static List<List<string>> Recipes()
    {
        var result=new List<List<string>>();var bases=IngredientCatalog.BaseIngredients;
        for(int i=0;i<bases.Length;i++)for(int j=i;j<bases.Length;j++){
            var pair=new List<string>{bases[i],bases[j]};if(PotionRecipes.Create(pair)!=null)result.Add(pair);
            foreach(var add in IngredientCatalog.Additives){var list=new List<string>(pair){add};if(PotionRecipes.Create(list)!=null)result.Add(list);}
        }
        return result;
    }
    static void Artwork(BagController b,List<List<string>> recipes)
    {
        const string path="Assets/Art/Potion/PotionVisualLibrary.asset";
        var library=AssetDatabase.LoadAssetAtPath<PotionVisualLibrary>(path);
        if(library==null){library=ScriptableObject.CreateInstance<PotionVisualLibrary>();AssetDatabase.CreateAsset(library,path);}
        var entries=new List<PotionVisualLibrary.Entry>(library.entries??new PotionVisualLibrary.Entry[0]);
        foreach(var list in recipes){string name=PotionRecipes.Create(list).potionName;if(!entries.Any(e=>e!=null&&e.potionName==name))entries.Add(new PotionVisualLibrary.Entry{potionName=name});}
        library.entries=entries.ToArray();EditorUtility.SetDirty(library);Bind(b,"potionVisuals",library);
    }
    static Sprite Fallback(BagController b,List<string> list)
    {
        if(list.Contains("홍등열매"))return Ref<Sprite>(b,"redPotionSprite");
        if(list.Contains("갑각잎"))return Ref<Sprite>(b,"tealPotionSprite");
        if(list.Contains("새살꽃")||list.Contains("바람씨앗"))return Ref<Sprite>(b,"yellowPotionSprite");
        return Ref<Sprite>(b,"bluePotionSprite");
    }
    static void Codex(BattleHudUI hud,BagController b,IngredientTooltipUI tooltip,List<List<string>> recipes)
    {
        var page=Ref<RectTransform>(hud,"codexPage");var scroll=Ref<ScrollRect>(hud,"codexScroll");Ref<TMP_Text>(hud,"codexText").gameObject.SetActive(false);
        var old=scroll.viewport.Find("PotionGalleryContent");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var content=Rect("PotionGalleryContent",scroll.viewport);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=Vector2.zero;
        var grid=content.gameObject.AddComponent<GridLayoutGroup>();grid.cellSize=new Vector2(270,154);grid.spacing=new Vector2(16,16);grid.padding=new RectOffset(8,8,8,8);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=4;grid.childAlignment=TextAnchor.UpperCenter;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=content;scroll.vertical=true;scroll.horizontal=false;
        var sr=scroll.transform as RectTransform;sr.offsetMin=new Vector2(0,42);
        var ui=page.GetComponent<PotionCodexUI>();if(ui==null)ui=page.gameObject.AddComponent<PotionCodexUI>();ui.slots=new PotionCodexUI.Slot[recipes.Count];ui.scroll=scroll;
        var hint=Text("GalleryHint",page,"물약에 마우스를 올리면 필요한 재료와 효과를 볼 수 있습니다.",20);hint.rectTransform.anchorMin=new Vector2(0,0);hint.rectTransform.anchorMax=new Vector2(1,0);hint.rectTransform.pivot=new Vector2(.5f,0);hint.rectTransform.offsetMin=Vector2.zero;hint.rectTransform.offsetMax=new Vector2(0,34);ui.hint=hint;
        for(int i=0;i<recipes.Count;i++){
            var list=recipes[i];var potion=PotionRecipes.Create(list);var card=Panel("Potion_"+potion.potionName,content);At(card.rectTransform,0,0,270,154);
            var entry=card.gameObject.AddComponent<GalleryEntryUI>();entry.tooltip=tooltip;entry.icon=MakeImage("PotionIcon",card.transform,Fallback(b,list));At(entry.icon.rectTransform,0,27,76,80);
            entry.nameText=Text("PotionName",card.transform,potion.potionName,23);At(entry.nameText.rectTransform,0,-45,246,58);entry.nameText.enableAutoSizing=true;entry.nameText.fontSizeMin=19;entry.nameText.fontSizeMax=23;entry.nameText.textWrappingMode=TextWrappingModes.Normal;
            entry.detail=PotionEffects.Describe(potion);ui.slots[i]=new PotionCodexUI.Slot{ingredients=list.ToArray(),entry=entry};card.gameObject.SetActive(list.Count==2);
        }
        Bind(hud,"potionGallery",ui);
    }
    static void Bag(BagController b,IngredientTooltipUI tooltip)
    {
        var panel=Ref<GameObject>(b,"bagPanel");var overlay=panel.GetComponent<Image>();overlay.sprite=null;overlay.type=Image.Type.Simple;overlay.color=new Color32(3,8,11,170);
        var window=panel.transform.Find("BagWindow");foreach(var label in window.GetComponentsInChildren<TMP_Text>(true))label.color=Ivory;
        var old=window.Find("RemainingMaterialsGrid");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root=Rect("RemainingMaterialsGrid",window);At(root,0,-28,1330,520);var grid=root.gameObject.AddComponent<GridLayoutGroup>();grid.cellSize=new Vector2(430,156);grid.spacing=new Vector2(16,16);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=3;grid.childAlignment=TextAnchor.UpperCenter;
        var ui=window.GetComponent<RemainingBagUI>();if(ui==null)ui=window.gameObject.AddComponent<RemainingBagUI>();ui.slots=new RemainingBagUI.Slot[IngredientCatalog.AllIngredients.Length];ui.summary=Ref<TMP_Text>(b,"bagContentsText");At(ui.summary.rectTransform,0,282,1240,42);ui.summary.fontSize=26;ui.summary.alignment=TextAlignmentOptions.Center;ui.summary.text="가방에 남은 재료 0개";
        ui.emptyMessage=Text("EmptyRemainingBag",window,"가방에 남은 재료가 없습니다.",28);At(ui.emptyMessage.rectTransform,0,0,1100,80);ui.emptyMessage.gameObject.SetActive(false);
        var hint=Text("RemainingBagHint",window,"손과 가마솥에 꺼낸 재료는 제외됩니다.",22);At(hint.rectTransform,0,-338,1300,38);
        for(int i=0;i<ui.slots.Length;i++){
            string ingredient=IngredientCatalog.AllIngredients[i];var card=Panel("Remaining_"+ingredient,root);At(card.rectTransform,0,0,430,156);
            var entry=card.gameObject.AddComponent<GalleryEntryUI>();entry.tooltip=tooltip;entry.icon=MakeImage("IngredientIcon",card.transform,Ref<Sprite>(b,Fields[i]));At(entry.icon.rectTransform,-150,0,88,112);
            entry.nameText=Text("IngredientName",card.transform,IngredientCatalog.DisplayName(ingredient),25);At(entry.nameText.rectTransform,52,28,260,66);entry.nameText.textWrappingMode=TextWrappingModes.Normal;entry.nameText.enableAutoSizing=true;entry.nameText.fontSizeMin=20;entry.nameText.fontSizeMax=25;
            entry.countText=Text("RemainingCount",card.transform,"× 1",25);At(entry.countText.rectTransform,52,-35,260,40);ui.slots[i]=new RemainingBagUI.Slot{ingredient=ingredient,entry=entry};
        }
        Bind(b,"remainingBagUI",ui);
    }
    static void Turn(Transform canvas)
    {
        var root=canvas.GetComponentInChildren<TurnBannerUI>(true);var banner=Ref<RectTransform>(root,"bannerRect").GetComponent<Image>();banner.sprite=null;banner.type=Image.Type.Simple;banner.color=new Color32(9,13,18,110);banner.raycastTarget=false;
        var shade=canvas.GetComponentsInChildren<Image>(true).First(x=>x.name=="TurnInputBlocker");shade.sprite=null;shade.type=Image.Type.Simple;shade.color=Color.clear;shade.raycastTarget=true;
    }
    static Image Panel(string n,Transform p){var im=MakeImage(n,p,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ForestTheme/Panel_Leather.png"));im.type=Image.Type.Sliced;im.preserveAspect=false;im.raycastTarget=true;return im;}
    static Image MakeImage(string n,Transform p,Sprite sprite){var old=p.Find(n);var r=old!=null?old as RectTransform:Rect(n,p);var im=r.GetComponent<Image>();if(im==null)im=r.gameObject.AddComponent<Image>();im.sprite=sprite;im.color=Color.white;im.raycastTarget=false;im.preserveAspect=true;return im;}
    static TMP_Text Text(string n,Transform p,string value,float size){var old=p.Find(n);var r=old!=null?old as RectTransform:Rect(n,p);var t=r.GetComponent<TMP_Text>();if(t==null)t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=Ivory;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static RectTransform Rect(string n,Transform p){var go=new GameObject(n,typeof(RectTransform));go.layer=5;go.transform.SetParent(p,false);return go.transform as RectTransform;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
