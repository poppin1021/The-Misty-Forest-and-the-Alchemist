using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 원본 픽셀과 기존 Sprite ID를 보관하고, 모든 연결을 씬/프리팹에 저장한다.
public static class CompleteUserArtInstaller
{
    const string Art="Assets/Art/UI/";
    static readonly string[] Atlases={"ATTACKICON","SITUATION","HEALTH","RELICS","POTION","POTION2","BATTLE BOTTOM","START SHOP","COLLECTOR SHOP"};
    static readonly Color Ink=new Color32(48,35,27,255),Ivory=new Color32(234,229,216,255);
    static TMP_FontAsset font;
    static Sprite S(string atlas,int i)=>AssetDatabase.LoadAllAssetsAtPath(Art+atlas+".png").OfType<Sprite>().Single(s=>s.name==atlas+"_"+i);
    static Sprite Named(string atlas,string name)=>AssetDatabase.LoadAllAssetsAtPath(Art+atlas+".png").OfType<Sprite>().Single(s=>s.name==name);
    static T Ref<T>(UnityEngine.Object o,string name)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(name).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string name,UnityEngine.Object value){var d=new SerializedObject(o);d.FindProperty(name).objectReferenceValue=value;d.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("Tools/안개숲/새 이미지 전체 적용 및 최신 UI 재적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        AssetDatabase.Refresh();font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        foreach(string a in Atlases)Import(a);
        WholeIcons();Libraries();CardPrefab();ShopBagReadoutFixInstaller.ApplyCardPrefab();
        MapNodeIconsInstaller.Install();
        foreach(string name in new[]{"BattleTest","Preparation","Exploration"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            if(name=="BattleTest"){Battle();ShopBagReadoutFixInstaller.ApplyBattle();}if(name=="Preparation")Preparation();if(name=="Exploration"){Collector();var exploration=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();ExplorationImageInstaller.Header(exploration);ExplorationImageInstaller.Choices(exploration);ExplorationImageInstaller.Collector(exploration);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        SceneView.RepaintAll();EditorApplication.RepaintProjectWindow();
        Debug.Log("PASS COMPLETE USER ART: nine new atlases, 70 potion mappings, ten relics, health/status/intent, two shops and battle workbench; all saved in editable Canvas, MAPICON and latest layout retained");
    }
    static void Import(string atlas)
    {
        var imp=(TextureImporter)AssetImporter.GetAtPath(Art+atlas+".png");if(imp==null)throw new Exception("이미지 없음: "+atlas);
        imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Multiple;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Bilinear;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.maxTextureSize=2048;
        var f=new SpriteDataProviderFactories();f.Init();var p=f.GetSpriteEditorDataProviderFromObject(imp);p.InitSpriteEditorDataProvider();var rects=p.GetSpriteRects();
        foreach(var r in rects)
        {
            bool panel=atlas=="START SHOP"&&(r.name.EndsWith("_5")||r.name.EndsWith("_6")||r.name.EndsWith("_7"))||atlas=="COLLECTOR SHOP"&&(r.rect.width/r.rect.height>1.5f)||atlas=="BATTLE BOTTOM"&&(r.name.EndsWith("_0")||r.name.EndsWith("_1")||r.name.EndsWith("_2"));
            if(panel)r.border=new Vector4(20,18,20,18);
            if(atlas=="HEALTH"&&(r.name=="HEALTH_0"||r.name=="HEALTH_1"||r.name=="HEALTH_3"))r.border=new Vector4(20,8,20,8);
            if(atlas=="BATTLE BOTTOM"&&(r.name.EndsWith("_7")||r.name.EndsWith("_8")))r.border=new Vector4(10,0,10,0);
        }
        p.SetSpriteRects(rects);p.Apply();imp.SaveAndReimport();
    }
    static void AddRect(string atlas,string name,Rect rect,Vector4 border)
    {
        var imp=(TextureImporter)AssetImporter.GetAtPath(Art+atlas+".png");var f=new SpriteDataProviderFactories();f.Init();var p=f.GetSpriteEditorDataProviderFromObject(imp);p.InitSpriteEditorDataProvider();var list=p.GetSpriteRects().ToList();
        var s=list.FirstOrDefault(r=>r.name==name);if(s==null){s=new SpriteRect{name=name,spriteID=GUID.Generate()};list.Add(s);}s.rect=rect;s.border=border;s.pivot=new Vector2(.5f,.5f);s.alignment=SpriteAlignment.Center;
        p.SetSpriteRects(list.ToArray());p.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(list.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));p.Apply();imp.SaveAndReimport();
    }
    static void WholeIcons()
    {
        // 자동 분할로 떨어져 있던 표식도 하나의 완전한 Sprite로 연결한다.
        AddRect("SITUATION","StatusWeak",new Rect(599,387,104,122),Vector4.zero);
        int[,] b={{83,355,175,164},{361,355,205,168},{686,357,183,161},{80,96,161,170},{374,99,189,165},{677,94,179,169}};
        string[] n={"IntentAttack","IntentPrepare","IntentBleed","IntentWeak","IntentCorrupt","IntentStrength"};
        for(int i=0;i<n.Length;i++)AddRect("ATTACKICON",n[i],new Rect(b[i,0],b[i,1],b[i,2],b[i,3]),Vector4.zero);
        // 수치가 인쇄된 예시 바 대신 글자 없는 빨간 부분만 사용한다.
        AddRect("HEALTH","HealthFill",new Rect(652,415,159,30),new Vector4(12,8,12,8));
    }
    static void Libraries()
    {
        var relics=AssetDatabase.LoadAssetAtPath<RelicVisualLibrary>("Assets/Art/Relics/RelicVisualLibrary.asset");
        relics.entries=RelicCatalog.All.Select((r,i)=>new RelicVisualLibrary.Entry{id=r.id,sprite=S("RELICS",i)}).ToArray();EditorUtility.SetDirty(relics);
        var potions=AssetDatabase.LoadAssetAtPath<PotionVisualLibrary>("Assets/Art/Potion/PotionVisualLibrary.asset");var entries=new List<PotionVisualLibrary.Entry>();
        var names=new[]{"폭발 물약","돌격 물약","생기폭발 물약","질풍 물약","철벽 물약","생명의 장막 물약","바람 장막 물약","치유 물약","생명의 바람 물약","태풍 물약"};
        var bases=IngredientCatalog.BaseIngredients;
        for(int i=0;i<bases.Length;i++)for(int j=i;j<bases.Length;j++)
        {
            var list=new List<string>{bases[i],bases[j]};
            foreach(string additive in new string[]{null}.Concat(IngredientCatalog.Additives))
            {
                var recipe=new List<string>(list);if(additive!=null)recipe.Add(additive);var p=PotionRecipes.Create(recipe);if(p==null)continue;
                Sprite sprite=list.Contains(IngredientCatalog.Mushroom)?S("POTION2",Array.IndexOf(IngredientCatalog.Additives,additive)):S("POTION",Array.IndexOf(names,PotionRecipes.GetBaseName(list)));
                entries.Add(new PotionVisualLibrary.Entry{potionName=p.potionName,sprite=sprite});
            }
        }
        if(entries.Count!=70||entries.Select(e=>e.potionName).Distinct().Count()!=70)throw new Exception("물약 목록 70종 확인 실패");
        potions.entries=entries.ToArray();EditorUtility.SetDirty(potions);
    }
    static void CardPrefab()
    {
        const string path="Assets/Prefabs/IngredientSelectionCard.prefab";var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var card=root.GetComponent<IngredientSelectionCardUI>();root.GetComponent<Image>().color=Color.clear;
            At(Ref<Image>(card,"ingredientIcon").rectTransform,-118,15,100,110);
            var title=Ref<TMP_Text>(card,"ingredientNameText");At(title.rectTransform,55,57,226,44);title.fontSize=24;title.enableAutoSizing=true;title.fontSizeMin=18;title.fontSizeMax=24;title.color=Ink;
            var price=Ref<TMP_Text>(card,"priceStockText");At(price.rectTransform,48,9,248,42);price.fontSize=19;price.color=Ink;
            var minus=Ref<Button>(card,"minusButton");At((RectTransform)minus.transform,-17,-55,48,46);ButtonArt(minus,S("START SHOP",13));
            var plus=Ref<Button>(card,"plusButton");At((RectTransform)plus.transform,132,-55,48,46);ButtonArt(plus,S("START SHOP",12));
            foreach(var b in new[]{minus,plus})foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))t.gameObject.SetActive(false);
            var count=Ref<TMP_Text>(card,"amountText");At(count.rectTransform,57,-55,85,44);count.color=Ink;count.fontSize=27;
            var board=Picture("QuantityPlate",root.transform,S("START SHOP",14),57,-55,86,44);board.transform.SetAsFirstSibling();
            // 귀퉁이 장식이 있는 카드 받침. 각 재료는 기존 한 카드 안에서 증감한다.
            var plate=Picture("ProductPaper",root.transform,S("START SHOP",5),0,0,366,186,true);plate.color=new Color(1,1,1,.90f);plate.transform.SetAsFirstSibling();
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static void Battle()
    {
        var b=UnityEngine.Object.FindAnyObjectByType<BagController>();var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas.transform;
        var footer=canvas.Find("CraftingMatImage");Paint(footer.GetComponent<Image>(),S("BATTLE BOTTOM",0),true);
        Paint(footer.Find("HandPanel").GetComponent<Image>(),S("BATTLE BOTTOM",1),true);Paint(footer.Find("RecipePanelImage").GetComponent<Image>(),S("BATTLE BOTTOM",2),true);
        var pot=footer.Find("CauldronImage").GetComponent<Image>();Paint(pot,S("BATTLE BOTTOM",3));
        Picture("BrewLiquid",pot.transform,S("BATTLE BOTTOM",6),0,0,145,145).transform.SetAsFirstSibling();
        Picture("LeftHandle",pot.transform,S("BATTLE BOTTOM",4),-102,0,32,64);Picture("RightHandle",pot.transform,S("BATTLE BOTTOM",5),102,0,32,64);
        ButtonArt(Ref<Button>(b,"craftButton"),S("COLLECTOR SHOP",9));ButtonArt(footer.GetComponentsInChildren<Button>(true).Single(x=>x.name=="EndTurnButton"),S("COLLECTOR SHOP",9));
        var bag=footer.GetComponentsInChildren<Button>(true).Single(x=>x.name=="BagButton");Paint(bag.GetComponent<Image>(),S("START SHOP",17));bag.GetComponent<Image>().preserveAspect=true;
        foreach(var text in bag.GetComponentsInChildren<TMP_Text>(true))At(text.rectTransform,0,-27,130,35);
        var old=bag.transform.Find("MenuIcon");if(old!=null)old.gameObject.SetActive(false);
        foreach(var sb in footer.GetComponentsInChildren<Scrollbar>(true)){Paint(sb.GetComponent<Image>(),S("BATTLE BOTTOM",7),true);Paint(sb.handleRect.GetComponent<Image>(),S("BATTLE BOTTOM",8),true);sb.GetComponent<Image>().raycastTarget=true;sb.handleRect.GetComponent<Image>().raycastTarget=true;}
        foreach(var bar in new[]{Ref<Slider>(b,"playerHPBar"),Ref<Slider>(b,"enemyHPBar")})
        {
            Paint(bar.transform.Find("Background").GetComponent<Image>(),S("HEALTH",0),true);
            var fill=bar.fillRect.GetComponent<Image>();Paint(fill,Named("HEALTH","HealthFill"),true);
            var area=bar.fillRect.parent as RectTransform;Stretch(area);area.offsetMin=new Vector2(6,5);area.offsetMax=new Vector2(-6,-5);bar.fillRect.offsetMin=bar.fillRect.offsetMax=Vector2.zero;
            var armor=bar.transform.Find(bar==Ref<Slider>(b,"playerHPBar")?"ArmorFrame":"EnemyArmorFrame");
            if(armor==null)armor=bar.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r=>r.gameObject==Ref<GameObject>(b,bar==Ref<Slider>(b,"playerHPBar")?"playerArmorFrame":"enemyArmorFrame"));
            if(armor!=null){Paint(armor.GetComponent<Image>(),S("HEALTH",3),true);Stretch((RectTransform)armor);((RectTransform)armor).offsetMin=new Vector2(-5,-5);((RectTransform)armor).offsetMax=new Vector2(5,5);armor.SetAsFirstSibling();}
        }
        var status=UnityEngine.Object.FindAnyObjectByType<CombatStatusUI>(FindObjectsInactive.Include);var slots=new SerializedObject(status).FindProperty("slots");
        int[] index={0,1,2,3,5,6,7,8,9,10,11};
        for(int i=0;i<slots.arraySize;i++){var slot=slots.GetArrayElementAtIndex(i);var key=(CombatMark)slot.FindPropertyRelative("key").enumValueIndex;var root=(GameObject)slot.FindPropertyRelative("root").objectReferenceValue;Paint(root.transform.Find("Icon").GetComponent<Image>(),key==CombatMark.Weak?Named("SITUATION","StatusWeak"):S("SITUATION",index[(int)key]));}
        var intent=UnityEngine.Object.FindAnyObjectByType<EnemyIntentUI>(FindObjectsInactive.Include);
        var fields=new[]{"attackSprite","preparationSprite","shieldSprite","weakSprite","strengthSprite","bleedSprite","corruptionSprite","attackBleedSprite","attackWeakSprite","attackCorruptionSprite","attackStrengthSprite"};
        var sprites=new[]{Named("ATTACKICON","IntentAttack"),Named("ATTACKICON","IntentPrepare"),S("SITUATION",0),Named("SITUATION","StatusWeak"),S("SITUATION",1),S("SITUATION",8),S("SITUATION",9),Named("ATTACKICON","IntentBleed"),Named("ATTACKICON","IntentWeak"),Named("ATTACKICON","IntentCorrupt"),Named("ATTACKICON","IntentStrength")};
        for(int i=0;i<fields.Length;i++)Bind(intent,fields[i],sprites[i]);
        Bind(b,"potionVisuals",AssetDatabase.LoadAssetAtPath<PotionVisualLibrary>("Assets/Art/Potion/PotionVisualLibrary.asset"));
        Bind(b,"redPotionSprite",S("POTION",0));Bind(b,"tealPotionSprite",S("POTION",4));Bind(b,"yellowPotionSprite",S("POTION",9));Bind(b,"bluePotionSprite",S("POTION2",0));
        var shield=Ref<Image>(b,"enemyArmorIcon");if(shield!=null)Paint(shield,S("SITUATION",0));
    }
    static void Preparation()
    {
        var c=UnityEngine.Object.FindAnyObjectByType<PreparationController>();var canvas=c.GetComponentInParent<Canvas>()?.rootCanvas.transform??UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas.transform;
        Picture("ShopShelfArt",canvas,S("START SHOP",2),-260,-95,1250,690).transform.SetSiblingIndex(1);
        var title=canvas.Find("TitleText").GetComponent<TMP_Text>();At(title.rectTransform,-610,420,590,84);title.text="숲 입구 재료 상점";title.color=Ink;title.fontSize=34;
        var sign=Picture("ShopTitleBoard",canvas,S("START SHOP",0),-610,420,650,135);sign.transform.SetSiblingIndex(title.transform.GetSiblingIndex());title.transform.SetAsLastSibling();
        var guide=Ref<TMP_Text>(c,"guideText");guide.gameObject.SetActive(false);
        var tutorial=UnityEngine.Object.FindAnyObjectByType<TutorialDirector>(FindObjectsInactive.Include);if(tutorial!=null)Bind(tutorial,"ordinaryGuide",null);
        var coins=Ref<TMP_Text>(c,"selectionCountText");At(coins.rectTransform,580,435,610,60);coins.fontSize=25;coins.color=Ink;coins.enableAutoSizing=true;coins.fontSizeMin=21;coins.fontSizeMax=25;
        var coinBoard=Picture("ShopCoinBoard",canvas,S("START SHOP",4),580,435,640,95);coinBoard.transform.SetSiblingIndex(coins.transform.GetSiblingIndex());coins.transform.SetAsLastSibling();
        var news=Ref<TMP_Text>(c,"marketNewsText");var panel=news.transform.parent.GetComponent<Image>();Paint(panel,S("START SHOP",1),true);At(panel.rectTransform,0,275,1770,134);Stretch(news.rectTransform);news.rectTransform.offsetMin=new Vector2(30,12);news.rectTransform.offsetMax=new Vector2(-30,-12);news.fontSize=24;news.color=Ink;
        var list=Ref<Transform>(c,"ingredientList")as RectTransform;At(list,-260,-95,1190,650);var grid=list.GetComponent<GridLayoutGroup>();grid.cellSize=new Vector2(366,186);grid.spacing=new Vector2(22,34);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=3;grid.childAlignment=TextAnchor.MiddleCenter;grid.padding=new RectOffset(0,0,0,0);
        var cart=Picture("ShoppingCart",canvas,S("START SHOP",3),670,-100,410,700);var ui=cart.GetComponent<PreparationCartUI>()??cart.gameObject.AddComponent<PreparationCartUI>();ui.rows=new PreparationCartUI.Row[9];
        Text("CartTitle",cart.transform,"장바구니",0,220,350,50,30,Ink);
        var data=new SerializedObject(c).FindProperty("ingredientSprites");ui.ingredientSprites=new Sprite[data.arraySize];for(int i=0;i<data.arraySize;i++)ui.ingredientSprites[i]=(Sprite)data.GetArrayElementAtIndex(i).objectReferenceValue;
        for(int i=0;i<9;i++){var row=Rect("CartRow"+i,cart.transform);At(row,0,170-i*36,350,34);var icon=Picture("Icon",row,ui.ingredientSprites[i],-142,0,30,32);var text=Text("Name",row,"",22,0,270,34,21,Ink);text.alignment=TextAlignmentOptions.Left;ui.rows[i]=new PreparationCartUI.Row{root=row.gameObject,icon=icon,text=text};}
        ui.summary=Text("CartSummary",cart.transform,"총 0개\n구매 금액 0 코인",0,-181,350,72,24,Ink);
        var depart=Ref<Button>(c,"departButton");depart.transform.SetParent(cart.transform,false);At((RectTransform)depart.transform,0,-275,350,78);ButtonArt(depart,S("START SHOP",6));foreach(var t in depart.GetComponentsInChildren<TMP_Text>(true)){t.text="숲으로 출발 →";t.color=Ink;t.fontSize=28;}
        var status=Ref<TMP_Text>(c,"statusText");At(status.rectTransform,-240,-475,1280,62);status.fontSize=22;
        Bind(c,"cartUI",ui);
    }
    static void Collector()
    {
        var shop=UnityEngine.Object.FindAnyObjectByType<MapMerchantUI>(FindObjectsInactive.Include);var root=(RectTransform)shop.transform;At(root,0,-25,1800,850);root.GetComponent<Image>().color=Color.clear;
        var portrait=root.Find("CollectorPortrait").GetComponent<Image>();Paint(portrait,S("COLLECTOR SHOP",0));At(portrait.rectTransform,-625,-20,430,580);portrait.preserveAspect=true;
        foreach(string name in new[]{"WagonWheelLeft","WagonWheelRight"}){var t=root.Find(name);if(t!=null)t.gameObject.SetActive(false);}
        var shelf=root.Find("CollectorShelves")??root.Find("WagonDisplay");shelf.name="CollectorShelves";Paint(shelf.GetComponent<Image>(),S("COLLECTOR SHOP",1));At((RectTransform)shelf,225,-5,1120,540);
        Picture("ShopCounter",root,S("COLLECTOR SHOP",2),225,-316,1230,133).transform.SetSiblingIndex(shelf.GetSiblingIndex()+1);
        var title=root.Find("ShopTitle").GetComponent<TMP_Text>();At(title.rectTransform,-625,330,470,65);title.text="수집상의 야영지";title.color=Ink;
        Picture("CollectorTitlePaper",root,S("COLLECTOR SHOP",8),-625,330,500,110).transform.SetSiblingIndex(title.transform.GetSiblingIndex());title.transform.SetAsLastSibling();
        var lore=root.Find("CollectorDialogue").GetComponent<TMP_Text>();At(lore.rectTransform,-625,-345,470,110);lore.fontSize=22;
        for(int i=0;i<shop.slots.Length;i++)
        {
            var s=shop.slots[i];At((RectTransform)s.root.transform,-360+(i%3)*360,i<3?136:-130,330,240);s.root.GetComponent<Image>().color=Color.clear;
            At(s.icon.rectTransform,-70,25,100,114);At(s.name.rectTransform,55,75,200,50);s.name.color=Ivory;s.name.fontSize=22;
            At(s.price.rectTransform,60,20,170,35);s.price.color=Ivory;At(s.stock.rectTransform,60,-22,170,30);s.stock.color=Ivory;
            At((RectTransform)s.buy.transform,55,-79,160,52);ButtonArt(s.buy,S("COLLECTOR SHOP",4));s.buy.transition=Selectable.Transition.SpriteSwap;s.buy.spriteState=new SpriteState{highlightedSprite=S("COLLECTOR SHOP",5),pressedSprite=S("COLLECTOR SHOP",6),disabledSprite=S("COLLECTOR SHOP",7)};s.label.color=Ivory;
        }
        var money=shop.coins.transform.parent.GetComponent<Image>();Paint(money,S("COLLECTOR SHOP",3),true);At(money.rectTransform,650,342,260,75);shop.coins.color=Ink;
        ButtonArt(shop.leave,S("COLLECTOR SHOP",9));At((RectTransform)shop.leave.transform,560,-392,350,58);shop.leave.transform.SetAsLastSibling();
        Picture("ShopLantern",root,S("COLLECTOR SHOP",15),-376,-240,65,104);Picture("ShelfCloth",root,S("COLLECTOR SHOP",16),-210,-360,180,110);
    }
    static RectTransform Rect(string name,Transform parent){var t=parent.Find(name)as RectTransform;if(t!=null)return t;var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return(RectTransform)go.transform;}
    static Image Picture(string name,Transform parent,Sprite sprite,float x,float y,float w,float h,bool sliced=false){var r=Rect(name,parent);At(r,x,y,w,h);var im=r.GetComponent<Image>()??r.gameObject.AddComponent<Image>();Paint(im,sprite,sliced);return im;}
    static TMP_Text Text(string name,Transform parent,string content,float x,float y,float w,float h,int size,Color color){var r=Rect(name,parent);At(r,x,y,w,h);var t=r.GetComponent<TMP_Text>()??r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=content;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static void Paint(Image im,Sprite sprite,bool sliced=false){if(im==null)return;im.sprite=sprite;im.overrideSprite=null;im.color=Color.white;im.type=sliced?Image.Type.Sliced:Image.Type.Simple;im.preserveAspect=false;im.raycastTarget=false;}
    static void ButtonArt(Button button,Sprite sprite){Paint(button.targetGraphic as Image??button.GetComponent<Image>(),sprite,true);button.targetGraphic.raycastTarget=true;button.transition=Selectable.Transition.ColorTint;var c=button.colors;c.normalColor=Color.white;c.highlightedColor=new Color32(245,234,211,255);c.pressedColor=new Color32(166,153,133,255);c.disabledColor=new Color32(147,147,147,180);button.colors=c;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
}
