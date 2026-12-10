using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ReadabilityKeywordsInstaller
{
    public const string GlossaryPath="Assets/Prefabs/KeywordGlossary.asset";
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Link(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(o);}
    [MenuItem("Tools/안개숲/튜토리얼 가독성과 키워드 설명창 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;var glossary=AssetDatabase.LoadAssetAtPath<KeywordGlossary>(GlossaryPath);
        if(glossary==null){glossary=ScriptableObject.CreateInstance<KeywordGlossary>();glossary.entries=KeywordGlossary.Defaults();AssetDatabase.CreateAsset(glossary,GlossaryPath);}
        foreach(string name in new[]{"Preparation","BattleTest","Exploration"}){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            glossary=AssetDatabase.LoadAssetAtPath<KeywordGlossary>(GlossaryPath);
            if(glossary==null)throw new Exception("키워드 사전을 불러오지 못했습니다.");
            var draw=glossary.entries.FirstOrDefault(e=>e.id=="draw");if(draw!=null&&draw.description==KeywordGlossary.Defaults().First(e=>e.id=="draw").description){draw.description="가방에서 표시된 수만큼 재료를 꺼내 손에 추가합니다.";EditorUtility.SetDirty(glossary);}
            var repeat=glossary.entries.FirstOrDefault(e=>e.id=="repeat");if(repeat!=null){repeat.aliases=(repeat.aliases??Array.Empty<string>()).Concat(new[]{"다음 내 턴:"}).Distinct().ToArray();EditorUtility.SetDirty(glossary);}
            foreach(var tip in UnityEngine.Object.FindObjectsByType<IngredientTooltipUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))Tooltip(tip,glossary);
            var director=UnityEngine.Object.FindAnyObjectByType<TutorialDirector>();
            if(director!=null){
                bool shop=name=="Preparation";Guide(Ref<TutorialGuideUI>(director,"guide"),shop?0:1);
                var free=Ref<TutorialGuideUI>(director,"shopFreeGuide");if(shop&&free!=null)Guide(free,2);
                Pages(director,shop);
            }
            if(name=="Preparation"){var shop=UnityEngine.Object.FindAnyObjectByType<PreparationController>();var news=Ref<TMP_Text>(shop,"marketNewsText");news.margin=new Vector4(34,8,26,8);news.fontSize=22;news.enableAutoSizing=false;EditorUtility.SetDirty(news);}
            if(name=="BattleTest"){
                var b=UnityEngine.Object.FindAnyObjectByType<BagController>();var text=Ref<TMP_Text>(b,"recipeText");var hint=text.GetComponent<RecipeDetailTooltip>()??text.gameObject.AddComponent<RecipeDetailTooltip>();hint.battle=b;hint.detail=text;hint.tooltip=Ref<IngredientTooltipUI>(b,"ingredientTooltip");text.raycastTarget=true;EditorUtility.SetDirty(hint);
            }
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("씬 저장 실패: "+name);
        }
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS READABILITY KEYWORDS INSTALL: Canvas spotlight masks and exact action targets, short editable tutorial pages, shared editable keyword glossary and paired tooltip panels in three scenes");
    }
    static void Guide(TutorialGuideUI ui,int mode)
    {
        var panel=(RectTransform)ui.transform.Find("GuidePanel");bool footer=mode==2;
        if(footer)At(panel,0,-455,1760,154);else if(mode==0)At(panel,670,-30,430,410);else At(panel,-30,125,620,410);
        float width=footer?1420:panel.sizeDelta.x-48;float x=footer?-120:0;
        var title=Ref<TMP_Text>(ui,"title");var desc=Ref<TMP_Text>(ui,"description");var action=Ref<TMP_Text>(ui,"instruction");
        At(title.transform,footer?-20:x,footer?44:panel.sizeDelta.y*.5f-90,footer?1220:width,footer?36:48);Style(title,footer?25:29);title.fontStyle=FontStyles.Bold;
        At(desc.transform,x,footer?5:panel.sizeDelta.y*.5f-163,width,footer?28:88);Style(desc,footer?22:24);
        At(action.transform,x,footer?-36:-panel.sizeDelta.y*.5f+116,width,footer?42:78);Style(action,footer?22:25);action.color=new Color32(171,236,242,255);action.fontStyle=FontStyles.Bold;
        var step=ChildText("GuideStep",panel,title);At(step.transform,footer?-740:0,footer?44:panel.sizeDelta.y*.5f-36,footer?180:width,26);Style(step,18);step.color=new Color32(193,189,177,255);Link(ui,"progressLabel",step);
        var label=ChildText("ActionCaption",panel,desc);label.text="지금 할 일";label.gameObject.SetActive(!footer);At(label.transform,0,-panel.sizeDelta.y*.5f+172,width,24);Style(label,18);label.color=new Color32(193,189,177,255);
        var next=Ref<Button>(ui,"nextButton");var skip=Ref<Button>(ui,"skipButton");
        At(next.transform,footer?770:panel.sizeDelta.x*.25f,footer?-32:-panel.sizeDelta.y*.5f+39,footer?180:panel.sizeDelta.x*.4f,48);
        At(skip.transform,footer?770:-panel.sizeDelta.x*.25f,footer?30:-panel.sizeDelta.y*.5f+39,footer?180:panel.sizeDelta.x*.4f,48);
        foreach(var b in new[]{next,skip})foreach(var text in b.GetComponentsInChildren<TMP_Text>(true)){Style(text,20);text.alignment=TextAlignmentOptions.Center;}
        var frame=Ref<RectTransform>(ui,"focusFrame");At(frame,0,0,100,100);frame.SetSiblingIndex(0);
        var frameImage=frame.GetComponentInChildren<Image>(true);Link(ui,"focusOutline",frameImage);
        foreach(var edge in frame.GetComponentsInChildren<Image>(true)){edge.color=new Color32(126,231,244,255);edge.raycastTarget=false;var outline=edge.GetComponent<Outline>()??edge.gameObject.AddComponent<Outline>();outline.effectColor=Color.black;outline.effectDistance=new Vector2(3,-3);}
        var data=new SerializedObject(ui);var array=data.FindProperty("dimPanels");array.arraySize=4;
        for(int i=3;i>=0;i--){var dim=Image("SpotlightDim"+i,ui.transform,null);At(dim.transform,0,0,1,1);dim.transform.SetSiblingIndex(0);dim.color=new Color(0,0,0,.66f);dim.raycastTarget=false;dim.gameObject.SetActive(false);array.GetArrayElementAtIndex(i).objectReferenceValue=dim;}
        data.FindProperty("focusPadding").vector2Value=new Vector2(24,24);data.ApplyModifiedPropertiesWithoutUndo();
        panel.SetAsLastSibling();var group=Ref<CanvasGroup>(ui,"visibility");group.alpha=0;group.blocksRaycasts=false;frame.gameObject.SetActive(false);EditorUtility.SetDirty(ui);
    }
    static void Tooltip(IngredientTooltipUI tip,KeywordGlossary glossary)
    {
        Link(tip,"glossary",glossary);var main=Ref<RectTransform>(tip,"window");var source=Ref<TMP_Text>(tip,"ingredientDescription");source.richText=true;
        var side=Image("KeywordWindow",tip.transform,main.GetComponent<Image>());side.color=new Color32(43,40,36,252);var border=side.GetComponent<Outline>()??side.gameObject.AddComponent<Outline>();border.effectColor=new Color32(154,146,128,255);border.effectDistance=new Vector2(1,-1);var r=side.rectTransform;At(r,0,0,350,350);r.pivot=new Vector2(0,1);side.raycastTarget=false;
        var heading=ChildText("KeywordHeading",r,source);heading.text="키워드";Style(heading,23);heading.fontStyle=FontStyles.Bold;heading.rectTransform.anchorMin=new Vector2(0,1);heading.rectTransform.anchorMax=Vector2.one;heading.rectTransform.pivot=new Vector2(.5f,1);heading.rectTransform.anchoredPosition=new Vector2(0,-16);heading.rectTransform.sizeDelta=new Vector2(-40,32);
        var viewport=Rect("KeywordViewport",r);Stretch(viewport,20,20,62,18);if(viewport.GetComponent<RectMask2D>()==null)viewport.gameObject.AddComponent<RectMask2D>();var hit=viewport.GetComponent<Image>()??viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
        var body=ChildText("KeywordDefinitions",viewport,source);Style(body,21);body.richText=true;body.text="";var br=body.rectTransform;br.anchorMin=new Vector2(0,1);br.anchorMax=Vector2.one;br.pivot=new Vector2(.5f,1);br.anchoredPosition=Vector2.zero;br.sizeDelta=new Vector2(0,240);
        var scroll=side.GetComponent<ScrollRect>()??side.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=br;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=24;
        Link(tip,"keywordWindow",r);Link(tip,"keywordBody",body);Link(tip,"keywordScroll",scroll);side.gameObject.SetActive(false);
        Ref<CanvasGroup>(tip,"visibility").alpha=0;
    }
    static void Pages(TutorialDirector director,bool shop)
    {
        string[][] rows=shop?new[]{
            new[]{"숲으로 떠날 준비","여기서 산 재료로 가방을 꾸립니다. 매 턴 이 가방에서 재료를 꺼냅니다.","다음을 눌러 첫 재료를 준비하세요."},
            new[]{"재료 확인","재료 두 개를 섞으면 물약이 됩니다.","홍등열매와 갑각잎부터 준비하세요."},
            new[]{"첫 공격 재료","홍등열매는 적에게 피해를 줍니다.","강조된 + 버튼으로 홍등열매를 1개 담으세요."},
            new[]{"방어 재료 준비","갑각잎은 방어도를 줍니다. 홍등열매와 함께 섞어볼 거예요.","강조된 + 버튼으로 갑각잎을 1개 담으세요."},
            new[]{"구매 예산 확인","남은 코인과 장바구니를 확인하세요. 구매는 출발할 때 확정됩니다.","확인했다면 다음을 누르세요."},
            new[]{"오늘의 숲 소식","풍년인 재료는 싸지고, 공급이 부족한 재료는 비싸집니다. 구매 한도도 달라집니다.","소식을 읽고 다음을 누르세요."},
            new[]{"두 재료로 물약 만들기","재료는 두 개씩 섞습니다. 같은 재료 두 개도 사용할 수 있습니다.","첫 연습에서는 홍등열매 + 갑각잎을 사용합니다."},
            new[]{"이제 자유롭게 구매","홍등열매·갑각잎을 각 1개 이상 포함해 재료를 총 5개 이상 담으세요.","준비가 됐다면 숲으로 출발하세요."}
        }:new[]{
            new[]{"첫 물약을 만들어봅시다","작은 멧돼지가 길을 막았습니다. 공격과 방어를 함께 해볼 거예요.","다음을 눌러 연습을 시작하세요."},
            new[]{"홍등열매 넣기","손에 든 재료는 가방에서 꺼낸 재료입니다. 클릭해서 가마솥에 넣을 수 있습니다.","강조된 홍등열매를 누르세요."},
            new[]{"갑각잎 섞기","오른쪽에는 현재 손의 재료로 만들 수 있는 물약이 보입니다.","강조된 갑각잎을 눌러 가마솥에 넣으세요."},
            new[]{"돌격 물약 제조","홍등열매 + 갑각잎은 기본 피해 6과 방어도 4를 줍니다.","강조된 제조 버튼을 누르세요."},
            new[]{"적의 다음 행동 확인","적의 예고 피해는 4입니다. 얻은 방어도 4로 모두 막을 수 있습니다.","예고 아이콘에 마우스를 올려본 뒤 다음을 누르세요."},
            new[]{"내 턴 마치기","턴을 마치면 적이 예고한 행동을 합니다.","강조된 턴 종료 버튼을 누르세요."},
            new[]{"방어 결과 확인","방어도가 적의 공격을 막습니다. 공격이 끝나면 다시 내 턴입니다.","적의 행동이 끝날 때까지 기다리세요."},
            new[]{"이제 직접 조합하세요","매 턴 재료를 새로 꺼냅니다. 방어도는 초기화되고, 남은 체력은 다음 전투에도 이어집니다.","물약을 만들어 적을 물리치세요."}
        };
        var s=new SerializedObject(director);var pages=s.FindProperty(shop?"shopPages":"battlePages");for(int i=0;i<Math.Min(rows.Length,pages.arraySize);i++){var row=pages.GetArrayElementAtIndex(i);row.FindPropertyRelative("title").stringValue=rows[i][0];row.FindPropertyRelative("description").stringValue=rows[i][1];row.FindPropertyRelative("action").stringValue=rows[i][2];}s.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(director);
    }
    static TMP_Text ChildText(string name,Transform parent,TMP_Text source){var child=parent.Find(name);if(child!=null)return child.GetComponent<TMP_Text>();var t=UnityEngine.Object.Instantiate(source,parent,false);t.name=name;t.raycastTarget=false;return t;}
    static Image Image(string name,Transform parent,Image source){var child=parent.Find(name);if(child!=null)return child.GetComponent<Image>();var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var image=go.GetComponent<Image>();if(source!=null){image.sprite=source.sprite;image.type=source.type;image.color=source.color;}else image.color=Color.black;return image;}
    static RectTransform Rect(string name,Transform parent){var child=parent.Find(name);if(child!=null)return child as RectTransform;var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);return go.transform as RectTransform;}
    static void At(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r,float l,float right,float top,float bottom){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(l,bottom);r.offsetMax=new Vector2(-right,-top);}
    static void Style(TMP_Text t,float size){t.fontSize=size;t.enableAutoSizing=false;t.textWrappingMode=TextWrappingModes.Normal;t.alignment=TextAlignmentOptions.MidlineLeft;t.color=new Color32(242,239,229,255);t.raycastTarget=false;t.margin=Vector4.zero;}
}
