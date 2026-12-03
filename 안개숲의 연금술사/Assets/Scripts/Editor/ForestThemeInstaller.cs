using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴를 실행할 때만 배치한다. 재생 중 위치나 스킨을 다시 생성하지 않는다.
public static class ForestThemeInstaller
{
    const string Art="Assets/Art/UI/ForestTheme/";
    static TMP_FontAsset font;
    static Color Ivory=new Color32(232,225,207,255),Ink=new Color32(40,36,36,255);
    static Sprite S(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+n+".png");
    static T Ref<T>(object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject((UnityEngine.Object)o).FindProperty(n).objectReferenceValue;
    static void Bind(object o,string n,UnityEngine.Object value){var s=new SerializedObject((UnityEngine.Object)o);s.FindProperty(n).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("Tools/안개숲/최신 어두운 UI와 수집상 상점 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        foreach(string file in Directory.GetFiles(Art,"*.png")){
            var imp=(TextureImporter)AssetImporter.GetAtPath(file);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.spriteBorder=Path.GetFileName(file).StartsWith("Panel_")?new Vector4(26,26,26,26):Vector4.zero;imp.SaveAndReimport();
        }
        foreach(string sceneName in new[]{"BattleTest","Exploration","Preparation","Title"}){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
            Common(canvas.transform);
            if(sceneName=="BattleTest")Battle(canvas);
            if(sceneName=="Exploration")Shop(canvas);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        foreach(string name in new[]{"TokenButton","RecipeOption","IngredientSelectionCard"}){
            string path="Assets/Prefabs/"+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try{
                if(name=="TokenButton"){
                    var image=root.GetComponent<Image>();image.sprite=null;image.color=Color.clear;image.raycastTarget=true;
                }else if(name=="RecipeOption"){
                    root.GetComponent<Image>().color=Color.clear;
                    foreach(var t in root.GetComponentsInChildren<TMP_Text>(true))t.color=Ink;
                }else {
                    Common(root.transform);Skin(root.GetComponent<Image>(),"Paper");
                    foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))if(text.GetComponentInParent<Button>()==null)text.color=Ink;
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        AssetDatabase.SaveAssets();Export();Debug.Log("PASS FOREST THEME INSTALL");
    }
    static void Skin(Image im,string panel){if(im==null)return;im.sprite=S("Panel_"+panel);im.type=Image.Type.Sliced;im.color=Color.white;}
    static void Common(Transform root)
    {
        foreach(var im in root.GetComponentsInChildren<Image>(true)){
            string n=im.name.ToLowerInvariant();
            if(n=="pausepanel"){im.sprite=null;im.type=Image.Type.Simple;im.color=new Color32(3,8,11,170);continue;}
            if(n=="bagpanel"){im.sprite=null;im.type=Image.Type.Simple;im.color=new Color32(3,8,11,170);continue;}
            if(n=="turninputblocker"){im.sprite=null;im.color=Color.clear;continue;}
            if(n=="turnbanner"){im.sprite=null;im.color=new Color32(9,13,18,110);continue;}
            if(n.Contains("background")&&im.sprite==null){im.color=new Color32(19,23,29,255);continue;}
            if(im.sprite!=null||im.color.a<.05f||n.Contains("fill")||n.Contains("handle")||n.Contains("scrollbar")||n.Contains("overlay")||n.Contains("shade")||n.Contains("mist")||n.Contains("line")||n.Contains("rule"))continue;
            if(im.rectTransform.rect.width>75&&im.rectTransform.rect.height>40)Skin(im,"Wood");
        }
        foreach(var b in root.GetComponentsInChildren<Button>(true)){
            if(b.GetComponent<Image>()!=null&&b.GetComponent<Image>().color.a>.05f){Skin(b.GetComponent<Image>(),"Wood");var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color32(209,219,223,255);colors.pressedColor=new Color32(150,165,172,255);colors.selectedColor=Color.white;colors.disabledColor=new Color32(103,106,112,150);b.colors=colors;}
            if(b.GetComponent<GameButtonSound>()==null)b.gameObject.AddComponent<GameButtonSound>();
            foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))t.color=Ivory;
        }
    }
    static void Battle(Canvas canvas)
    {
        var c=canvas.transform;var hud=canvas.GetComponentInChildren<BattleHudUI>(true);var top=hud.transform.Find("TopBar");Skin(top.GetComponent<Image>(),"Leather");
        var rule=top.Find("GoldRule");if(rule!=null)rule.GetComponent<Image>().color=new Color32(91,85,79,255);
        var portrait=top.Find("Portrait") as RectTransform;At(portrait,40-960,0,52,56);
        var hp=Ref<TMP_Text>(hud,"healthText");At(hp.rectTransform,234-960,0,190,52);hp.fontSize=27;hp.text="60 / 60";hp.color=Ivory;
        var heart=Icon("HeartIcon",top,"Heart",109-960,0,40,40);
        Icon("ShieldIcon",top,"Shield",378-960,0,40,40);
        var armor=Text("ArmorValue",top,"0",27,Ivory);At(armor.rectTransform,435-960,0,58,52);Bind(hud,"armorText",armor);
        var area=Ref<TMP_Text>(hud,"locationText");At(area.rectTransform,680-960,0,300,52);area.fontSize=26;area.text="안개숲 · 1 / 8";area.color=new Color32(199,168,127,255);
        var turn=Ref<TMP_Text>(hud,"currentTurnText");At(turn.rectTransform,1010-960,0,335,52);turn.fontSize=25;turn.enableAutoSizing=true;turn.fontSizeMin=20;turn.fontSizeMax=25;turn.text="1턴 · 플레이어의 턴";
        var tip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);
        var map=Ref<Button>(hud,"mapButton");Menu(map,"Map",1275,84,tip,"지도","지나온 길과 다음 장소를 확인합니다.");
        var coin=Panel("CoinDisplay",top,"Wood");At(coin.rectTransform,1405-960,0,150,52);Icon("CoinIcon",coin.transform,"Coin",-43,0,34,34);
        var value=Text("CoinValue",coin.transform,"0",25,Ivory);At(value.rectTransform,21,0,92,46);Bind(hud,"coinText",value);Hint(coin.gameObject,tip,"보유 코인","상점에서 재료와 유물을 구매할 때 사용합니다.");coin.raycastTarget=true;
        var pouch=Ref<Button>(hud,"pouchButton");Menu(pouch,"Pouch",1570,150,tip,"전체 재료 주머니","손패와 가방을 포함한 나의 전체 재료를 확인합니다.");
        var pcount=Ref<TMP_Text>(hud,"pouchCountText");pcount.gameObject.SetActive(true);At(pcount.rectTransform,33,0,66,44);pcount.fontSize=25;pcount.text="0";pcount.color=Ivory;var pouchIcon=pouch.transform.Find("MenuIcon")as RectTransform;pouchIcon.anchoredPosition=new Vector2(-34,0);
        Menu(Ref<Button>(hud,"codexButton"),"Book",1720,84,tip,"물약 도감","재료 조합과 물약 효과를 확인합니다.");
        Menu(Ref<Button>(hud,"settingsButton"),"Gear",1840,84,tip,"설정","일시정지, 소리, 전투 속도, 저장과 나가기를 엽니다.");
        var data=new SerializedObject(hud);data.FindProperty("iconLabels").boolValue=true;data.ApplyModifiedPropertiesWithoutUndo();
        var footer=c.Find("CraftingMatImage");Skin(footer.GetComponent<Image>(),"Leather");var hand=footer.Find("HandPanel");Skin(hand.GetComponent<Image>(),"Leather");
        var recipe=footer.Find("RecipePanelImage");Skin(recipe.GetComponent<Image>(),"Paper");foreach(var t in recipe.GetComponentsInChildren<TMP_Text>(true))t.color=Ink;
        var cauldron=footer.Find("CauldronImage").GetComponent<Image>();cauldron.sprite=S("Icon_Cauldron");cauldron.color=Color.white;cauldron.preserveAspect=true;
        var bag=UnityEngine.Object.FindAnyObjectByType<BagController>();
        var armorFrame=Ref<GameObject>(bag,"playerArmorFrame").GetComponent<Image>();armorFrame.sprite=null;armorFrame.type=Image.Type.Simple;armorFrame.color=new Color32(56,104,161,255);armorFrame.raycastTarget=false;
        var grid=Ref<Transform>(bag,"handArea").GetComponent<GridLayoutGroup>();grid.childAlignment=TextAnchor.UpperLeft;
        // 정렬용 레이아웃만 유지하며 개별 슬롯 그림은 없다.
        foreach(var image in Ref<Transform>(bag,"handArea").GetComponentsInChildren<Image>(true))if(image.name!="TokenIcon")image.color=Color.clear;
        foreach(var bar in new[]{Ref<Slider>(bag,"playerHPBar"),Ref<Slider>(bag,"enemyHPBar")}){
            var background=bar.transform.Find("Background").GetComponent<Image>();Skin(background,"Wood");
            var fill=bar.fillRect.GetComponent<Image>();fill.color=new Color32(146,49,50,255);
        }
    }
    static void Menu(Button b,string icon,float x,float w,IngredientTooltipUI tip,string title,string detail)
    {
        At(b.transform as RectTransform,x-960,0,w,52);Skin(b.GetComponent<Image>(),"Wood");foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))t.gameObject.SetActive(false);
        Icon("MenuIcon",b.transform,icon,0,0,38,38);Hint(b.gameObject,tip,title,detail);
    }
    static void Shop(Canvas canvas)
    {
        var owner=canvas.GetComponentInChildren<ForestExplorationUI>(true);if(owner==null)return;
        var old=canvas.transform.Find("CollectorShop");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root=Panel("CollectorShop",canvas.transform,"Leather");At(root.rectTransform,0,-50,1800,780);root.raycastTarget=true;
        var shop=root.gameObject.AddComponent<MapMerchantUI>();shop.slots=new MapMerchantUI.Slot[6];shop.relicLibrary=AssetDatabase.LoadAssetAtPath<RelicVisualLibrary>("Assets/Art/Relics/RelicVisualLibrary.asset");
        // 기존 재료 이미지를 연결한다. 새 이미지를 실행 중에 생성하지 않는다.
        var prep=EditorSceneManager.OpenScene("Assets/Scenes/Preparation.unity",OpenSceneMode.Additive);var preparation=UnityEngine.Object.FindAnyObjectByType<PreparationController>();shop.ingredients=RefSprites(preparation);EditorSceneManager.CloseScene(prep,true);
        var tip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);if(tip==null){var type=typeof(IngredientTooltipInstaller);tip=(IngredientTooltipUI)type.GetMethod("Build",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{canvas.transform,font});}
        var title=Text("ShopTitle",root.transform,"수집상의 야영지",34,Ivory);At(title.rectTransform,-590,330,510,55);
        Icon("CollectorPortrait",root.transform,"Collector",-640,-10,350,440);
        var lore=Text("CollectorDialogue",root.transform,"방호석 안쪽은 아직 안개가 옅지.\n필요한 물건이 있나?",23,Ivory);At(lore.rectTransform,-640,-275,420,90);
        var wagon=Panel("WagonDisplay",root.transform,"Wood");At(wagon.rectTransform,220,20,1190,590);
        Icon("WagonWheelLeft",root.transform,"WagonWheel",-210,-305,128,128);Icon("WagonWheelRight",root.transform,"WagonWheel",670,-305,128,128);
        for(int i=0;i<6;i++){
            var card=Panel("Offer"+i,wagon.transform,"Paper");At(card.rectTransform,-390+(i%3)*390,i<3?139:-139,364,250);card.raycastTarget=true;
            var image=Icon("ItemIcon",card.transform,"Coin",-90,28,112,118);
            var name=Text("ItemName",card.transform,"상품",22,Ink);At(name.rectTransform,55,85,230,40);name.enableAutoSizing=true;name.fontSizeMin=17;name.fontSizeMax=22;
            var price=Text("Price",card.transform,"12 코인",22,Ink);At(price.rectTransform,77,25,165,38);
            var stock=Text("Stock",card.transform,"재고 1",19,Ink);At(stock.rectTransform,77,-17,165,32);
            var button=NewButton("BuyButton",card.transform,"구매",90,-83,140,44,out var label);
            var hint=Hint(card.gameObject,tip,"상품","");
            shop.slots[i]=new MapMerchantUI.Slot{root=card.gameObject,icon=image,name=name,price=price,stock=stock,buy=button,label=label,hint=hint};
        }
        var money=Panel("Money",root.transform,"Wood");At(money.rectTransform,650,342,260,52);Icon("CoinIcon",money.transform,"Coin",-80,0,36,36);shop.coins=Text("Coins",money.transform,"0",28,Ivory);At(shop.coins.rectTransform,24,0,160,45);
        shop.leave=NewButton("LeaveShop",root.transform,"지도로 돌아가기",540,-340,340,58,out _);
        Bind(owner,"merchantUI",shop);root.gameObject.SetActive(false);
    }
    static Sprite[] RefSprites(PreparationController c){var s=new SerializedObject(c).FindProperty("ingredientSprites");var result=new Sprite[s.arraySize];for(int i=0;i<result.Length;i++)result[i]=(Sprite)s.GetArrayElementAtIndex(i).objectReferenceValue;return result;}
    static UIHoverHint Hint(GameObject go,IngredientTooltipUI tip,string title,string detail){var h=go.GetComponent<UIHoverHint>();if(h==null)h=go.AddComponent<UIHoverHint>();h.tooltip=tip;h.title=title;h.description=detail;return h;}
    static Button NewButton(string n,Transform p,string label,float x,float y,float w,float h,out TMP_Text text){var im=Panel(n,p,"Wood");At(im.rectTransform,x,y,w,h);im.raycastTarget=true;var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;im.gameObject.AddComponent<GameButtonSound>();text=Text("Label",im.transform,label,22,Ivory);Stretch(text.rectTransform);return b;}
    static Image Panel(string n,Transform p,string material){var old=p.Find(n);var r=old!=null?old as RectTransform:Rect(n,p);var im=r.GetComponent<Image>();if(im==null)im=r.gameObject.AddComponent<Image>();Skin(im,material);im.raycastTarget=false;return im;}
    static Image Icon(string n,Transform p,string sprite,float x,float y,float w,float h){var old=p.Find(n);var r=old!=null?old as RectTransform:Rect(n,p);var im=r.GetComponent<Image>();if(im==null)im=r.gameObject.AddComponent<Image>();im.sprite=S("Icon_"+sprite);im.color=Color.white;im.preserveAspect=true;im.raycastTarget=false;At(r,x,y,w,h);return im;}
    static TMP_Text Text(string n,Transform p,string text,float size,Color color){var old=p.Find(n);var r=old!=null?old as RectTransform:Rect(n,p);var t=r.GetComponent<TMP_Text>();if(t==null)t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static RectTransform Rect(string n,Transform p){var go=new GameObject(n,typeof(RectTransform));go.layer=5;go.transform.SetParent(p,false);return go.transform as RectTransform;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    static void Export()
    {
        var rows=new List<string>{"scene,path,width,height,x,y"};
        foreach(string name in new[]{"BattleTest","Exploration","Preparation","Title"}){
            EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;Canvas.ForceUpdateCanvases();
            foreach(var r in canvas.GetComponentsInChildren<RectTransform>(true)){
                string path=r.name;var p=r.parent;while(p!=null&&p!=canvas.transform){path=p.name+"/"+path;p=p.parent;}
                path=path.Replace("\r"," ").Replace("\n"," ").Replace(","," ");
                rows.Add(name+","+path+","+r.rect.width+","+r.rect.height+","+r.anchoredPosition.x+","+r.anchoredPosition.y);
            }
        }
        var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../Documentation/UI_Canvas_inventory.csv"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllLines(output,rows);
    }
}
