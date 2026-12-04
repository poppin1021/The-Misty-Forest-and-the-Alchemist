using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TutorialInstaller
{
    static TMP_FontAsset font;
    [MenuItem("Tools/안개숲/상점과 숲 입구 튜토리얼 연결")]
    public static void Install()
    {
        TutorialRepairInstaller.Install();
    }
    // 초기 제작용 레거시 생성기. 기존 프로젝트의 메뉴에서는 상점 전체 배치를 다시 만들지 않는다.
    public static void CreateLegacy()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var battleScene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();var b=new SerializedObject(battle);
        var hand=(Transform)b.FindProperty("handArea").objectReferenceValue;var canvas=hand.GetComponentInParent<Canvas>().rootCanvas;
        font=((TMP_Text)b.FindProperty("playerStatusText").objectReferenceValue).font;
        if(canvas.transform.Find("TutorialGuide")==null)
        {
            var director=Guide(canvas.transform,true);Link(director,"battle",battle);
            Link(director,"endTurn",canvas.transform.Find("EndTurnButton"));Link(battle,"tutorialDirector",director);
            var tooltip=(IngredientTooltipUI)b.FindProperty("ingredientTooltip").objectReferenceValue;
            // 상점에도 같은 편집 가능한 설명창을 복사하기 위해 임시 프리팹으로 보관한다.
            PrefabUtility.SaveAsPrefabAsset(tooltip.gameObject,"Assets/TutorialTooltipTransfer.prefab");
        }
        else
        {
            var tooltip=(IngredientTooltipUI)b.FindProperty("ingredientTooltip").objectReferenceValue;
            PrefabUtility.SaveAsPrefabAsset(tooltip.gameObject,"Assets/TutorialTooltipTransfer.prefab");
        }
        EditorSceneManager.MarkSceneDirty(battleScene);EditorSceneManager.SaveScene(battleScene);
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Preparation.unity");
        var shop=UnityEngine.Object.FindAnyObjectByType<PreparationController>();var s=new SerializedObject(shop);
        var list=(RectTransform)s.FindProperty("ingredientList").objectReferenceValue;canvas=list.GetComponentInParent<Canvas>().rootCanvas;
        if(canvas.transform.Find("TutorialGuide")==null)
        {
            var director=Guide(canvas.transform,false);Link(director,"shop",shop);
            Link(director,"ordinaryGuide",((TMP_Text)s.FindProperty("guideText").objectReferenceValue).gameObject);Link(shop,"tutorialDirector",director);
        }
        var root=canvas.transform;
        At(root.Find("TitleText") as RectTransform,0,490,1440,70);
        At(((TMP_Text)s.FindProperty("selectionCountText").objectReferenceValue).rectTransform,0,430,1440,45);
        var originalGuide=(TMP_Text)s.FindProperty("guideText").objectReferenceValue;
        At(originalGuide.rectTransform,0,-345,1400,90);originalGuide.text="재료에 마우스를 올려 효과를 확인하세요.\n구매한 재료는 매 턴 가방에서 다시 꺼내 씁니다.";
        originalGuide.fontSize=24;originalGuide.enableAutoSizing=false;
        At(list,0,-10,1440,540);
        var grid=list.GetComponent<GridLayoutGroup>();if(grid!=null){grid.cellSize=new Vector2(440,164);grid.spacing=new Vector2(18,14);grid.childAlignment=TextAnchor.MiddleCenter;}
        var depart=(Button)s.FindProperty("departButton").objectReferenceValue;At(depart.transform as RectTransform,0,-500,360,60);
        TMP_Text news=(TMP_Text)s.FindProperty("marketNewsText").objectReferenceValue;
        if(news==null)
        {
            var panel=Image("MarketNewsPanel",root,new Color32(40,53,48,245));At(panel.rectTransform,0,335,1440,100);
            news=Text("MarketNewsText",panel.transform,"오늘의 숲 소식\n풍작과 공급 부족에 따라 가격과 구매 한도가 바뀝니다.",22);
            Stretch(news.rectTransform,16,10);news.alignment=TextAlignmentOptions.MidlineLeft;Link(shop,"marketNewsText",news);
        }
        TMP_Text status=(TMP_Text)s.FindProperty("statusText").objectReferenceValue;
        if(status==null){status=Text("MarketStatusText",root,"재료를 최소 다섯 개 담아주세요.",22);At(status.rectTransform,0,-450,1440,28);Link(shop,"statusText",status);}
        if(s.FindProperty("ingredientTooltip").objectReferenceValue==null)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TutorialTooltipTransfer.prefab");
            var tooltip=UnityEngine.Object.Instantiate(prefab,root,false);tooltip.name="ShopIngredientTooltip";
            Link(shop,"ingredientTooltip",tooltip.GetComponent<IngredientTooltipUI>());
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        AssetDatabase.DeleteAsset("Assets/TutorialTooltipTransfer.prefab");
        const string cardPath="Assets/Prefabs/IngredientSelectionCard.prefab";
        var card=PrefabUtility.LoadPrefabContents(cardPath);
        try
        {
            var ui=card.GetComponent<IngredientSelectionCardUI>();
            typeof(IngredientSelectionCardUI).GetMethod("ConfigureCompactLayout",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,null);
            typeof(IngredientSelectionCardUI).GetMethod("CreatePriceLabel",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,null);
            if(card.GetComponent<ShopIngredientTooltip>()==null)card.AddComponent<ShopIngredientTooltip>();
            PrefabUtility.SaveAsPrefabAsset(card,cardPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(card);}
        AssetDatabase.SaveAssets();Debug.Log("PASS TUTORIAL INSTALL: two editable Canvas guides, shop tooltips/news, prefab layout connected");
    }
    static TutorialDirector Guide(Transform parent,bool battle)
    {
        var root=Rect("TutorialGuide",parent);Stretch(root);var group=root.gameObject.AddComponent<CanvasGroup>();group.alpha=1;
        var ui=root.gameObject.AddComponent<TutorialGuideUI>();var director=root.gameObject.AddComponent<TutorialDirector>();
        Link(director,"guide",ui);Link(ui,"visibility",group);
        var panel=Image("GuidePanel",root,new Color32(22,33,38,248));
        At(panel.rectTransform,battle?-330:0,battle?380:-360,battle?1120:1440,battle?190:150);
        var line=panel.gameObject.AddComponent<Outline>();line.effectColor=new Color32(211,179,110,255);line.effectDistance=new Vector2(1,-1);
        float width=battle?1120:1440;
        var title=Text("GuideTitle",panel.transform,"튜토리얼 안내",25);At(title.rectTransform,-110,battle?66:52,width-300,34);title.alignment=TextAlignmentOptions.MidlineLeft;
        var description=Text("GuideDescription",panel.transform,"안내 문구는 TutorialDirector의 상점 안내 문구와 숲 입구 안내 문구에서 수정할 수 있습니다.",battle?22:23);
        At(description.rectTransform,-110,battle?9:6,width-300,battle?70:58);description.alignment=TextAlignmentOptions.MidlineLeft;
        var instruction=Text("GuideInstruction",panel.transform,"강조된 부분을 확인하고 안내에 따라 진행하세요.",battle?19:20);At(instruction.rectTransform,-110,battle?-64:-48,width-300,32);instruction.alignment=TextAlignmentOptions.MidlineLeft;instruction.color=new Color32(243,207,126,255);
        var next=Button("NextButton",panel.transform,"다음",new Color32(166,125,65,255));At(next.transform as RectTransform,width/2-112,-33,180,44);
        var skip=Button("SkipButton",panel.transform,"안내 건너뛰기",new Color32(61,76,82,255));At(skip.transform as RectTransform,width/2-112,28,180,44);
        var focus=Rect("FocusFrame",root);At(focus,0,0,400,180);
        Edge(focus,"Top",new Vector2(0,1),Vector2.one,new Vector2(0,3));
        Edge(focus,"Bottom",Vector2.zero,new Vector2(1,0),new Vector2(0,3));
        Edge(focus,"Left",Vector2.zero,new Vector2(0,1),new Vector2(3,0));
        Edge(focus,"Right",new Vector2(1,0),Vector2.one,new Vector2(3,0));
        focus.gameObject.SetActive(false);
        Link(ui,"title",title);Link(ui,"description",description);Link(ui,"instruction",instruction);Link(ui,"nextLabel",next.GetComponentInChildren<TMP_Text>());
        Link(ui,"nextButton",next);Link(ui,"skipButton",skip);Link(ui,"focusFrame",focus);
        return director;
    }
    static void Edge(Transform p,string n,Vector2 min,Vector2 max,Vector2 size)
    {var e=Image(n,p,new Color32(255,207,103,255));e.raycastTarget=false;e.rectTransform.anchorMin=min;e.rectTransform.anchorMax=max;e.rectTransform.sizeDelta=size;e.rectTransform.anchoredPosition=Vector2.zero;}
    static Button Button(string n,Transform parent,string label,Color c)
    {var image=Image(n,parent,c);var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;var t=Text("Text",image.transform,label,21);Stretch(t.rectTransform,5,3);return b;}
    static TMP_Text Text(string n,Transform p,string text,float size)
    {var t=Rect(n,p).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=new Color32(245,238,218,255);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;}
    static Image Image(string n,Transform p,Color c){var i=Rect(n,p).gameObject.AddComponent<Image>();i.color=c;return i;}
    static RectTransform Rect(string n,Transform p){var o=new GameObject(n,typeof(RectTransform));o.layer=5;o.transform.SetParent(p,false);return o.transform as RectTransform;}
    static void At(RectTransform r,float x,float y,float w,float h){if(r==null)return;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r,float x=0,float y=0){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(x,y);r.offsetMax=new Vector2(-x,-y);}
    static void Link(UnityEngine.Object o,string field,UnityEngine.Object v){var so=new SerializedObject(o);so.FindProperty(field).objectReferenceValue=v;so.ApplyModifiedPropertiesWithoutUndo();}
}
