using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

// 사용자 원화의 기존 Sprite ID를 유지한다. 실행 중 생성하지 않고 씬/프리팹에 저장한다.
public static class UserUiArtInstaller
{
    public const string MainPath="Assets/Art/UI/MAINUI.png",IconsPath="Assets/Art/UI/ICON1.png";
    static Sprite frame;static Sprite[] icons;
    static readonly Color Ivory=new Color32(234,229,216,255);
    static readonly Dictionary<string,int> IconIndex=new Dictionary<string,int>{
        {"Icon_Map",0},{"Icon_Pouch",1},{"Icon_Book",2},{"Icon_Gear",3},
        {"Icon_Heart",4},{"Icon_Shield",5},{"Icon_Coin",6},{"Icon_Bag",7},{"Status_Armor",5}};
    public static int panelsChanged,iconsChanged;
    [MenuItem("Tools/안개숲/사용자 MAINUI와 ICON1 원화 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Import();panelsChanged=iconsChanged=0;
        foreach(string name in new[]{"BattleTest","Exploration","Preparation","Title","Prologue"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).Where(c=>c.isRootCanvas)){Apply(canvas.transform);RestoreDedicated(canvas.transform);}
            if(name=="BattleTest")Battle();
            if(name=="Title")TitleSlots();
            if(name=="Preparation")Preparation();
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("씬 저장 실패: "+name);
        }
        foreach(string name in new[]{"TokenButton","RecipeOption","IngredientSelectionCard"})
        {
            string path="Assets/Prefabs/"+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                Apply(root.transform);
                RestoreDedicated(root.transform);
                if(name=="TokenButton")
                {var bg=root.GetComponent<Image>();if(bg!=null){bg.sprite=null;bg.color=Color.clear;}}
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        AssetDatabase.SaveAssets();Debug.Log("PASS USER UI ART INSTALL: panels="+panelsChanged+", icon references="+iconsChanged+", existing sprite IDs preserved, five editable scenes and three prefabs");
    }
    static void Import()
    {
        foreach(string path in new[]{MainPath,IconsPath})
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(importer==null)throw new Exception("이미지 없음: "+path);
            importer.textureType=TextureImporterType.Sprite;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
            if(path==MainPath)
            {
                var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
                var rects=provider.GetSpriteRects();if(rects.Length!=1)throw new Exception("MAINUI의 기존 1개 Sprite를 확인해주세요.");
                rects[0].border=new Vector4(26,26,26,26);provider.SetSpriteRects(rects);provider.Apply();
            }
            importer.SaveAndReimport();
        }
        frame=AssetDatabase.LoadAllAssetsAtPath(MainPath).OfType<Sprite>().Single();
        var all=AssetDatabase.LoadAllAssetsAtPath(IconsPath).OfType<Sprite>().ToArray();icons=new Sprite[8];
        for(int i=0;i<8;i++){icons[i]=all.Single(s=>s.name=="ICON1_"+i);if(icons[i].rect.width<1)throw new Exception("아이콘 범위 오류");}
    }
    static bool OldPanel(Sprite sprite)=>sprite!=null&&AssetDatabase.GetAssetPath(sprite).StartsWith("Assets/Art/UI/ForestTheme/Panel_",StringComparison.Ordinal);
    static Sprite Replacement(Sprite sprite)
    {return sprite!=null&&IconIndex.TryGetValue(sprite.name,out int i)&&AssetDatabase.GetAssetPath(sprite).StartsWith("Assets/Art/UI/",StringComparison.Ordinal)?icons[i]:null;}
    static void Skin(Image image,float alpha=1f)
    {
        if(image==null||UsesDedicatedUi(image.transform)||image.sprite!=null&&AssetDatabase.GetAssetPath(image.sprite)==SelectedAudioMapInstaller.MapPath)return;image.sprite=frame;image.overrideSprite=null;image.type=Image.Type.Sliced;image.preserveAspect=false;
        image.color=new Color(1,1,1,alpha);panelsChanged++;EditorUtility.SetDirty(image);
    }
    static void LightText(Transform root)
    {
        foreach(var t in root.GetComponentsInChildren<TMP_Text>(true))
            if(!UsesDedicatedUi(t.transform)&&t.color.maxColorComponent<.45f){t.color=Ivory;EditorUtility.SetDirty(t);}
    }
    static void Apply(Transform root)
    {
        foreach(var image in root.GetComponentsInChildren<Image>(true))
        {
            var sprite=image.sprite;
            if(OldPanel(sprite)){Skin(image,image.color.a);LightText(image.transform);}
            else if(Replacement(sprite)!=null)
            {image.sprite=Replacement(sprite);image.overrideSprite=null;image.type=Image.Type.Simple;image.preserveAspect=true;image.color=new Color(1,1,1,image.color.a);iconsChanged++;EditorUtility.SetDirty(image);}
        }
        foreach(var button in root.GetComponentsInChildren<Button>(true))
        {
            var image=button.targetGraphic as Image;
            if(image==null||image.color.a<.01f||Replacement(image.sprite)!=null||image.sprite!=null&&AssetDatabase.GetAssetPath(image.sprite)==IconsPath)continue;
            if(button.GetComponent<TokenDragHandler>()!=null||button.GetComponent<RecipeOptionUI>()!=null)continue;
            Skin(image,image.color.a);LightText(button.transform);
        }
        foreach(var drop in root.GetComponentsInChildren<TMP_Dropdown>(true))
        {
            Skin(drop.GetComponent<Image>());if(drop.template!=null)Skin(drop.template.GetComponent<Image>());
            foreach(var t in drop.GetComponentsInChildren<TMP_Text>(true))t.color=Ivory;
            if(drop.template!=null)foreach(var toggle in drop.template.GetComponentsInChildren<Toggle>(true))
            {
                var image=toggle.targetGraphic as Image;if(image!=null)Skin(image);
                var c=toggle.colors;c.normalColor=Color.white;c.highlightedColor=new Color32(188,195,202,255);c.selectedColor=c.highlightedColor;c.pressedColor=new Color32(150,156,164,255);toggle.colors=c;
            }
        }
        // 체력 채움, 화면 가림막, 투명한 손패와 턴 안내 띠는 그대로 유지한다.
        foreach(var image in root.GetComponentsInChildren<Image>(true))
        {
            string n=image.name;
            if(n.StartsWith("MaterialRewardCard",StringComparison.Ordinal)||n=="MarketNewsPanel")Skin(image);
        }
        // 행동 예고처럼 Image 외부에 저장된 방어도 그림도 같은 아이콘으로 연결한다.
        foreach(var component in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if(component==null)continue;var data=new SerializedObject(component);var it=data.GetIterator();bool dirty=false;
            while(it.Next(true))
            {
                if(it.propertyType!=SerializedPropertyType.ObjectReference||!(it.objectReferenceValue is Sprite old))continue;
                var replacement=Replacement(old);if(replacement==null)continue;it.objectReferenceValue=replacement;dirty=true;iconsChanged++;
            }
            if(dirty){data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(component);}
        }
    }
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Battle()
    {
        var result=UnityEngine.Object.FindAnyObjectByType<BattleResultController>();var window=Ref<RectTransform>(result,"resultWindow");
        Skin(window.GetComponent<Image>(),.64f);LightText(window);
        var oldOutline=window.GetComponent<Outline>();if(oldOutline!=null)UnityEngine.Object.DestroyImmediate(oldOutline);
        var bag=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include).First(b=>b.name=="BagButton");
        var icon=bag.transform.Find("MenuIcon")as RectTransform;
        if(icon==null){var go=new GameObject("MenuIcon",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=5;go.transform.SetParent(bag.transform,false);icon=(RectTransform)go.transform;}
        icon.anchorMin=icon.anchorMax=icon.pivot=new Vector2(.5f,.5f);icon.anchoredPosition=new Vector2(-37,0);icon.sizeDelta=new Vector2(42,44);
        var im=icon.GetComponent<Image>();im.sprite=icons[7];im.preserveAspect=true;im.color=Color.white;im.raycastTarget=false;
        foreach(var t in bag.GetComponentsInChildren<TMP_Text>(true)){t.rectTransform.offsetMin=new Vector2(45,0);t.rectTransform.offsetMax=Vector2.zero;}
    }
    static void TitleSlots()
    {
        var owner=UnityEngine.Object.FindAnyObjectByType<SaveSlotController>(FindObjectsInactive.Include);var slots=new SerializedObject(owner).FindProperty("slotButtons");
        for(int i=0;i<slots.arraySize;i++)
        {
            var button=(Button)slots.GetArrayElementAtIndex(i).objectReferenceValue;
            foreach(var label in button.GetComponentsInChildren<TMP_Text>(true))
            {label.enableAutoSizing=true;label.fontSizeMax=32;label.fontSizeMin=20;label.textWrappingMode=TextWrappingModes.NoWrap;label.margin=new Vector4(14,12,14,12);}
        }
    }
    static void Preparation()
    {
        var owner=UnityEngine.Object.FindAnyObjectByType<PreparationController>();var button=Ref<Button>(owner,"departButton");var r=(RectTransform)button.transform;
        r.anchorMin=r.anchorMax=new Vector2(.5f,0);r.pivot=new Vector2(.5f,0);r.anchoredPosition=new Vector2(0,18);r.sizeDelta=new Vector2(360,64);
    }
    // 메인 UI는 공용 메뉴용이다. 상점과 전투 작업대는 전용 스킨을 유지한다.
    public static bool UsesDedicatedUi(Transform target)
    {
        for(var p=target;p!=null;p=p.parent)
        {
            if(p.name=="CraftingMatImage"||p.name=="CollectorShop"||p.GetComponent<IngredientSelectionCardUI>()!=null||p.GetComponent<RecipeOptionUI>()!=null)return true;
        }
        if(target.gameObject.scene.name!="Preparation")return false;
        for(var p=target;p!=null;p=p.parent)
            if(p.GetComponent<TutorialGuideUI>()!=null||p.GetComponent<IngredientTooltipUI>()!=null||p.name=="ShopIngredientTooltip")return false;
        return true;
    }
    static readonly Color PaperInk=new Color32(40,36,36,255);
    static void RestoreDedicated(Transform root)
    {
        foreach(var image in root.GetComponentsInChildren<Image>(true))
        {
            if(!UsesDedicatedUi(image.transform)||image.sprite==null)continue;
            string path=AssetDatabase.GetAssetPath(image.sprite);
            if(path!=MainPath&&!OldPanel(image.sprite))continue;
            bool paper=image.GetComponent<IngredientSelectionCardUI>()!=null||image.name=="RecipePanelImage"||image.transform.parent!=null&&image.transform.parent.name=="WagonDisplay"&&image.name.StartsWith("Offer",StringComparison.Ordinal);
            string style=paper?"Paper":image.name=="CraftingMatImage"||image.name=="HandPanel"||image.name=="CollectorShop"?"Leather":"Wood";
            image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ForestTheme/Panel_"+style+".png");image.overrideSprite=null;image.type=Image.Type.Sliced;image.preserveAspect=false;
            image.color=new Color(1,1,1,image.color.a);EditorUtility.SetDirty(image);
        }
        foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if(!UsesDedicatedUi(text.transform))continue;
            bool paper=text.GetComponentInParent<RecipeOptionUI>(true)!=null;
            for(var p=text.transform;p!=null;p=p.parent)
            {
                var im=p.GetComponent<Image>();if(im==null||im.color.a<.01f||im.sprite==null)continue;
                string path=AssetDatabase.GetAssetPath(im.sprite);if(!path.StartsWith("Assets/Art/UI/ForestTheme/Panel_",StringComparison.Ordinal))continue;
                paper=path.EndsWith("Panel_Paper.png",StringComparison.Ordinal);break;
            }
            text.color=paper?PaperInk:Ivory;EditorUtility.SetDirty(text);
        }
    }
}
