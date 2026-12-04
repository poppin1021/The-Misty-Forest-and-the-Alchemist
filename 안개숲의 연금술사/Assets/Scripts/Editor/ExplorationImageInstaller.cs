using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 숫자와 설명은 갱신하고, 이미지와 배치는 Exploration Canvas에 저장한다.
public static class ExplorationImageInstaller
{
    static TMP_FontAsset font;
    static readonly Color Ivory=new Color32(234,229,216,255),Gold=new Color32(214,189,138,255);
    static Sprite Part(string atlas,int n)=>AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/"+atlas+".png").OfType<Sprite>().Single(s=>s.name==atlas+"_"+n);
    static Sprite Named(string atlas,string name)=>AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/"+atlas+".png").OfType<Sprite>().Single(s=>s.name==name);
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string n,UnityEngine.Object v){var d=new SerializedObject(o);d.FindProperty(n).objectReferenceValue=v;d.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("Tools/안개숲/탐험 이미지 UI와 수집상 표시 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var previous=SceneManager.GetActiveScene().path;AssetDatabase.Refresh();
        foreach(string name in new[]{"Save","Home"}){var imp=(TextureImporter)AssetImporter.GetAtPath("Assets/Art/UI/NavigationIcons/"+name+".png");imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();}
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");var owner=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();Header(owner);Choices(owner);Collector(owner);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS EXPLORATION IMAGE UI: icon stats and map/save/home with hover hints; typed cost/reward image cards; merchant price coins/stock tags, lantern moved right 45px; editable Canvas saved");
    }
    public static void Header(ForestExplorationUI owner)
    {
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        var old=Ref<TMP_Text>(owner,"statusText");var top=old.transform.parent;old.gameObject.SetActive(false);
        var ui=top.GetComponent<ExplorationHeaderUI>()??top.gameObject.AddComponent<ExplorationHeaderUI>();
        Picture("HealthIcon",top,Part("ICON1",4),-900,0,40,40);ui.health=Text("HealthValue",top,"60 / 60",-785,0,180,50,27);
        Picture("CoinsIcon",top,Part("ICON1",6),-616,0,36,36);ui.coins=Text("CoinsValue",top,"0",-545,0,90,50,27);
        Picture("MaterialIcon",top,Part("ICON1",1),-410,0,42,42);ui.materials=Text("MaterialValue",top,"0",-340,0,80,50,27);
        var location=Ref<TMP_Text>(owner,"locationText");At(location.rectTransform,95,0,620,58);location.fontSize=26;location.enableAutoSizing=true;location.fontSizeMin=19;location.fontSizeMax=26;
        var tip=UnityEngine.Object.FindAnyObjectByType<IngredientTooltipUI>(FindObjectsInactive.Include);
        Menu(Ref<Button>(owner,"journalButton"),Part("ICON1",0),600,tip,"탐험 지도","지나온 장소와 다음 경로를 확인합니다.");
        Menu(Ref<Button>(owner,"saveButton"),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/NavigationIcons/Save.png"),720,tip,"저장","현재 진행 상황을 저장합니다.");
        Menu(Ref<Button>(owner,"titleButton"),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/NavigationIcons/Home.png"),840,tip,"타이틀로","진행을 저장하고 타이틀 화면으로 돌아갑니다.");
        Bind(owner,"imageHeader",ui);
    }
    static void Menu(Button b,Sprite sprite,float x,IngredientTooltipUI tip,string title,string description)
    {
        At((RectTransform)b.transform,x,0,88,56);foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))t.gameObject.SetActive(false);
        var im=Picture("MenuIcon",b.transform,sprite,0,0,40,40);im.preserveAspect=true;b.targetGraphic.raycastTarget=true;
        var hint=b.GetComponent<UIHoverHint>()??b.gameObject.AddComponent<UIHoverHint>();hint.tooltip=tip;hint.title=title;hint.description=description;hint.category="메뉴";
    }
    public static void Choices(ForestExplorationUI owner)
    {
        var buttons=new SerializedObject(owner).FindProperty("actionButtons");var labels=new SerializedObject(owner).FindProperty("actionLabels");var refs=new SerializedObject(owner);var cards=refs.FindProperty("imageChoices");cards.arraySize=buttons.arraySize;
        var merchant=UnityEngine.Object.FindAnyObjectByType<MapMerchantUI>(FindObjectsInactive.Include);
        for(int i=0;i<buttons.arraySize;i++)
        {
            var b=(Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue;At((RectTransform)b.transform,0,-75,430,230);
            var ui=b.GetComponent<ExplorationChoiceUI>()??b.gameObject.AddComponent<ExplorationChoiceUI>();
            ui.title=(TMP_Text)labels.GetArrayElementAtIndex(i).objectReferenceValue;At(ui.title.rectTransform,0,78,396,42);ui.title.fontSize=27;ui.title.enableAutoSizing=true;ui.title.fontSizeMin=21;ui.title.fontSizeMax=27;ui.title.color=Gold;
            ui.detail=Text("ChoiceDetail",b.transform,"비용과 보상을 확인하세요.",0,-66,390,76,20);ui.detail.enableAutoSizing=true;ui.detail.fontSizeMin=17;ui.detail.fontSizeMax=20;
            var row=Rect("ImageRow",b.transform);At(row,0,10,396,70);var layout=row.GetComponent<HorizontalLayoutGroup>()??row.gameObject.AddComponent<HorizontalLayoutGroup>();layout.spacing=16;layout.childAlignment=TextAnchor.MiddleCenter;layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=layout.childForceExpandHeight=false;
            MakeSlot(row,"Cost",out ui.costIcon,out ui.costValue);MakeSlot(row,"Reward",out ui.rewardIcon,out ui.rewardValue);MakeSlot(row,"Second",out ui.secondIcon,out ui.secondValue);
            ui.heart=Part("ICON1",4);ui.coin=Part("ICON1",6);ui.pouch=Part("ICON1",1);ui.unknown=Named("MAPICON","MapIcon_Event");ui.tea=Part("RELICS",6);ui.ingredients=merchant.ingredients;
            cards.GetArrayElementAtIndex(i).objectReferenceValue=ui;
        }
        refs.ApplyModifiedPropertiesWithoutUndo();
        var continued=Ref<Button>(owner,"continueButton");At((RectTransform)continued.transform,0,-280,580,64);
        var panel=Ref<GameObject>(owner,"siteRoot");var layoutOwner=panel.GetComponent<CenteredChoiceLayout>();if(layoutOwner!=null)layoutOwner.gap=28;
    }
    static void MakeSlot(Transform row,string name,out Image icon,out TMP_Text value)
    {
        var root=Rect(name,row);At(root,0,0,120,64);var le=root.GetComponent<LayoutElement>()??root.gameObject.AddComponent<LayoutElement>();le.preferredWidth=120;le.preferredHeight=64;le.flexibleWidth=0;
        icon=Picture("Icon",root,Part("ICON1",6),-31,0,50,54);icon.preserveAspect=true;value=Text("Value",root,"",28,0,60,46,26);
    }
    public static void Collector(ForestExplorationUI owner)
    {
        var shop=UnityEngine.Object.FindAnyObjectByType<MapMerchantUI>(FindObjectsInactive.Include);var lantern=shop.transform.Find("ShopLantern")as RectTransform;lantern.anchoredPosition=new Vector2(-331,-240);
        foreach(var s in shop.slots)
        {
            At(s.price.rectTransform,76,20,134,35);s.price.fontSize=23;
            Picture("PriceCoin",s.root.transform,Part("ICON1",6),-10,20,30,30);
            var stock=Picture("StockTag",s.root.transform,Part("COLLECTOR SHOP",4),60,-22,150,32);stock.type=Image.Type.Sliced;stock.preserveAspect=false;stock.transform.SetSiblingIndex(0);s.stock.fontSize=18;
            s.name.enableAutoSizing=true;s.name.fontSizeMin=17;s.name.fontSizeMax=22;
        }
        shop.coinPriceIcon=true;EditorUtility.SetDirty(shop);
    }
    static RectTransform Rect(string n,Transform p){var old=p.Find(n)as RectTransform;if(old!=null)return old;var go=new GameObject(n,typeof(RectTransform));go.layer=5;go.transform.SetParent(p,false);return(RectTransform)go.transform;}
    static Image Picture(string n,Transform p,Sprite s,float x,float y,float w,float h){var r=Rect(n,p);At(r,x,y,w,h);var im=r.GetComponent<Image>()??r.gameObject.AddComponent<Image>();im.sprite=s;im.overrideSprite=null;im.type=Image.Type.Simple;im.preserveAspect=true;im.color=Color.white;im.raycastTarget=false;return im;}
    static TMP_Text Text(string n,Transform p,string s,float x,float y,float w,float h,int size){var r=Rect(n,p);At(r,x,y,w,h);var t=r.GetComponent<TMP_Text>()??r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=s;t.color=Ivory;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
