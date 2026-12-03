using System;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 한 번 배치한 뒤 Canvas/프리팹에서 직접 편집한다. 실행 중 위치를 덮어쓰지 않는다.
public static class BattleLayoutInstaller
{
    static TMP_FontAsset font;
    static readonly Color Ink = new Color32(239,234,219,255), Muted = new Color32(186,199,195,255);
    static readonly Color PanelColor = new Color32(30,44,44,244), InnerColor = new Color32(47,62,59,245);
    [MenuItem("Tools/안개숲/전투 UI 정렬")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("재생을 중지해주세요.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        EditPrefabs();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle = UnityEngine.Object.FindAnyObjectByType<BagController>();
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
        var data = new SerializedObject(battle);
        Intent(data); Status(canvas.transform,data); Materials(canvas.transform,battle,data);
        Relics(canvas);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        scene = EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");
        canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas; Relics(canvas);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("PASS BATTLE LAYOUT INSTALL: editable HP status rows, bare intent and relic icons, six-column hand/visible drop area, independent recipe scrolls");
    }
    static T Ref<T>(SerializedObject data,string field) where T:UnityEngine.Object => (T)data.FindProperty(field).objectReferenceValue;
    static RectTransform R(UnityEngine.Object obj) => obj is GameObject go ? go.transform as RectTransform : ((Component)obj).transform as RectTransform;
    static void Intent(SerializedObject data)
    {
        var ui = Ref<EnemyIntentUI>(data,"enemyIntentUI"); var root = R(ui);
        root.GetComponent<Image>().color = Color.clear; root.GetComponent<Image>().raycastTarget = true;
        At(root,480,350,230,86);
        var fields = new SerializedObject(ui);
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true)) { text.outlineColor=new Color32(15,23,26,255); text.outlineWidth=.08f; }
        foreach (string name in new[]{"PrimaryIntent","SecondaryIntent"})
        {
            var row = root.Find(name) as RectTransform; At(row,0,0,100,82);
            foreach(var im in row.GetComponentsInChildren<Image>(true)) At(im.rectTransform,0,16,42,42);
            foreach(var text in row.GetComponentsInChildren<TMP_Text>(true)) { At(text.rectTransform,0,-24,100,34); text.fontSize=28; text.fontSizeMax=28; }
        }
        var accent=Ref<Image>(fields,"accent"); if(accent!=null)accent.gameObject.SetActive(false);
        var image=root.GetComponentInParent<Canvas>().transform.Find("EnemyImage").GetComponent<Image>();
        var anchor=image.transform.Find("EnemyReadout") as RectTransform;
        if(anchor==null)anchor=Rect("EnemyReadout",image.transform);
        anchor.anchorMin=anchor.anchorMax=new Vector2(.5f,0);anchor.pivot=new Vector2(.5f,0);anchor.sizeDelta=new Vector2(620,150);
        var follow=anchor.GetComponent<EnemyReadoutAnchorUI>()??anchor.gameObject.AddComponent<EnemyReadoutAnchorUI>();follow.enemyImage=image;follow.Refresh();
        root.SetParent(anchor,false);At(root,0,0,230,86);root.anchorMin=root.anchorMax=new Vector2(.5f,0);root.anchoredPosition=new Vector2(0,56);
        var nameText=Ref<TMP_Text>(data,"enemyNameText");nameText.transform.SetParent(anchor,false);At(nameText.rectTransform,0,0,620,36);nameText.rectTransform.anchorMin=nameText.rectTransform.anchorMax=new Vector2(.5f,0);nameText.rectTransform.anchoredPosition=new Vector2(0,124);
    }
    static void Status(Transform canvas,SerializedObject data)
    {
        var player=Ref<Slider>(data,"playerHPBar");var enemy=Ref<Slider>(data,"enemyHPBar");
        At(R(player),-480,-130,340,32);At(R(enemy),480,-130,340,32);
        var playerImage=canvas.Find("PlayerImage") as RectTransform;
        // 그림의 아래쪽 기준을 적과 통일한다. 공격/피격 모션은 이 위치를 기준으로 시작한다.
        playerImage.anchoredPosition=new Vector2(-480,-105-EnemyReadoutAnchorUI.DrawnRect(playerImage.GetComponent<Image>()).yMin);
        foreach(var bar in new[]{player,enemy})
            foreach(var t in bar.GetComponentsInChildren<TMP_Text>(true)){t.fontSize=23;t.enableAutoSizing=true;t.fontSizeMax=23;t.fontSizeMin=20;t.outlineColor=new Color32(20,25,25,255);t.outlineWidth=.12f;}
        foreach(var pair in new[]{new {name="PlayerEffects",bar=player},new{name="EnemyEffects",bar=enemy}})
        {
            var row=canvas.GetComponentsInChildren<RectTransform>(true).First(r=>r.name==pair.name);
            row.SetParent(pair.bar.transform,false);
            foreach(var old in row.GetComponents<LayoutGroup>())UnityEngine.Object.DestroyImmediate(old);
            row.anchorMin=row.anchorMax=new Vector2(.5f,0);row.pivot=new Vector2(.5f,1);row.anchoredPosition=new Vector2(0,-10);row.sizeDelta=new Vector2(340,78);
            var grid=row.gameObject.AddComponent<GridLayoutGroup>();grid.cellSize=new Vector2(62,34);grid.spacing=new Vector2(6,6);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=5;grid.childAlignment=TextAnchor.UpperLeft;grid.padding=new RectOffset(3,3,0,0);
            foreach(Transform slot in row)
            {
                var bg=slot.GetComponent<Image>();bg.color=Color.clear;bg.raycastTarget=true;
                var icon=slot.Find("Icon").GetComponent<Image>();At(icon.rectTransform,-15,0,28,28);
                var value=slot.Find("Value").GetComponent<TMP_Text>();At(value.rectTransform,15,0,32,32);value.fontSize=20;value.color=Ink;value.enableAutoSizing=true;value.fontSizeMin=16;value.fontSizeMax=20;value.outlineColor=new Color32(15,25,25,255);value.outlineWidth=.08f;
            }
        }
    }
    static void Relics(Canvas canvas)
    {
        var ui=canvas.GetComponentInChildren<RelicCollectionUI>(true);if(ui==null)throw new Exception("보유 유물 연결 없음");
        var tooltip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);
        if(tooltip==null)tooltip=(IngredientTooltipUI)typeof(IngredientTooltipInstaller).GetMethod("Build",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{canvas.transform,font});
        ui.iconsOnly=true;ui.stripLabel.gameObject.SetActive(false);
        var strip=R(ui.openButton);strip.GetComponent<Image>().color=Color.clear;strip.GetComponent<Image>().raycastTarget=false;
        strip.anchorMin=strip.anchorMax=new Vector2(0,1);strip.pivot=new Vector2(0,1);
        strip.anchoredPosition=ui.battle!=null?new Vector2(24,-72):new Vector2(24,-174);strip.sizeDelta=new Vector2(500,46);
        var group=strip.GetComponent<HorizontalLayoutGroup>()??strip.gameObject.AddComponent<HorizontalLayoutGroup>();group.spacing=8;group.childAlignment=TextAnchor.MiddleLeft;group.childControlHeight=group.childControlWidth=false;group.childForceExpandHeight=group.childForceExpandWidth=false;
        ui.openButton.transition=Selectable.Transition.None;
        foreach(var icon in ui.stripIcons)
        {
            At(icon.rectTransform,0,0,42,42);icon.raycastTarget=true;icon.preserveAspect=true;
            var hover=icon.GetComponent<RelicIconTooltip>()??icon.gameObject.AddComponent<RelicIconTooltip>();hover.owner=ui;hover.tooltip=tooltip;
        }
        EditorUtility.SetDirty(ui);
    }
    static void Materials(Transform canvas,BagController battle,SerializedObject data)
    {
        var footer=canvas.Find("CraftingMatImage") as RectTransform;footer.GetComponent<Image>().color=PanelColor;
        footer.anchorMin=footer.anchorMax=new Vector2(.5f,0);footer.pivot=new Vector2(.5f,0);footer.anchoredPosition=new Vector2(0,18);footer.sizeDelta=new Vector2(1760,270);
        if (footer.GetComponent<BattleMaterialsUI>() != null) return;
        // 하단의 조작 영역을 같은 부모 아래에 묶는다.
        var hand=R(Ref<Transform>(data,"handArea"));
        var handPanel=Panel("HandPanel",footer,InnerColor);At(handPanel.rectTransform,-530,0,660,230);
        var label=Text("HandCountText",handPanel.transform,"손에 든 재료  0",22,Ink);At(label.rectTransform,0,92,620,30);label.alignment=TextAlignmentOptions.Left;
        var handScroll=VerticalScroll("HandScroll",handPanel.transform,0,-18,624,176,out var viewport,out var handScrollbar);
        hand.SetParent(viewport,false);hand.anchorMin=new Vector2(0,1);hand.anchorMax=new Vector2(1,1);hand.pivot=new Vector2(.5f,1);hand.anchoredPosition=Vector2.zero;hand.sizeDelta=Vector2.zero;
        hand.GetComponent<Image>().color=Color.clear;hand.GetComponent<Image>().raycastTarget=false;
        var grid=hand.GetComponent<GridLayoutGroup>();grid.cellSize=new Vector2(80,80);grid.spacing=new Vector2(12,8);grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=6;grid.childAlignment=TextAnchor.UpperCenter;grid.padding=new RectOffset(4,4,4,4);
        var fit=hand.GetComponent<ContentSizeFitter>()??hand.gameObject.AddComponent<ContentSizeFitter>();fit.horizontalFit=ContentSizeFitter.FitMode.Unconstrained;fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        handScroll.content=hand;handScroll.verticalScrollbar=handScrollbar;handScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        var empty=Text("EmptyHandHint",handPanel.transform,"손에 든 재료가 없습니다.",21,Muted);At(empty.rectTransform,0,-18,580,60);
        var cauldron=canvas.Find("CauldronImage") as RectTransform;cauldron.SetParent(footer,false);At(cauldron,-50,20,186,186);
        var cauldronArea=R(Ref<Transform>(data,"cauldronArea"));At(cauldronArea,0,0,164,64);
        var potGrid=cauldronArea.GetComponent<GridLayoutGroup>();potGrid.cellSize=new Vector2(52,64);potGrid.spacing=new Vector2(4,0);potGrid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;potGrid.constraintCount=3;potGrid.childAlignment=TextAnchor.MiddleCenter;potGrid.padding=new RectOffset();
        var craft=Ref<Button>(data,"craftButton");craft.transform.SetParent(footer,false);At(R(craft),-50,-82,208,54);ButtonText(craft,"제조",26);
        var recipe=canvas.Find("RecipePanelImage") as RectTransform;recipe.SetParent(footer,false);At(recipe,390,0,580,230);recipe.GetComponent<Image>().color=InnerColor;
        var title=Text("RecipeGuideTitle",recipe,"조합 안내",22,Ink);At(title.rectTransform,0,92,548,30);title.alignment=TextAlignmentOptions.Left;
        var recipeScroll=Ref<ScrollRect>(data,"recipeScrollView");At(R(recipeScroll),0,-18,548,176);recipeScroll.GetComponent<Image>().color=Color.clear;
        var optionView=recipeScroll.viewport;optionView.anchorMin=Vector2.zero;optionView.anchorMax=Vector2.one;optionView.offsetMin=new Vector2(0,22);optionView.offsetMax=Vector2.zero;
        var options=recipeScroll.content;options.anchorMin=options.anchorMax=new Vector2(0,1);options.pivot=new Vector2(0,1);options.anchoredPosition=Vector2.zero;options.sizeDelta=new Vector2(0,150);
        var optionGroup=options.GetComponent<HorizontalLayoutGroup>();optionGroup.spacing=10;optionGroup.padding=new RectOffset(0,0,0,0);optionGroup.childAlignment=TextAnchor.UpperLeft;optionGroup.childControlWidth=optionGroup.childControlHeight=true;optionGroup.childForceExpandHeight=optionGroup.childForceExpandWidth=false;
        recipeScroll.horizontal=true;recipeScroll.vertical=false;recipeScroll.movementType=ScrollRect.MovementType.Clamped;
        if(recipeScroll.horizontalScrollbar!=null)
        {
            var sb=recipeScroll.horizontalScrollbar;var r=R(sb);r.anchorMin=new Vector2(0,0);r.anchorMax=new Vector2(1,0);r.pivot=new Vector2(.5f,0);r.offsetMin=Vector2.zero;r.offsetMax=new Vector2(0,14);StyleScrollbar(sb);
            recipeScroll.horizontalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        }
        var details=VerticalScroll("RecipeDetailsScroll",recipe,0,-18,548,176,out var detailView,out var detailBar);
        var recipeText=Ref<TMP_Text>(data,"recipeText");recipeText.transform.SetParent(detailView,false);var tr=recipeText.rectTransform;tr.anchorMin=new Vector2(0,1);tr.anchorMax=new Vector2(1,1);tr.pivot=new Vector2(.5f,1);tr.anchoredPosition=Vector2.zero;tr.sizeDelta=Vector2.zero;
        recipeText.color=Ink;recipeText.alignment=TextAlignmentOptions.TopLeft;recipeText.fontSize=22;recipeText.enableAutoSizing=false;recipeText.textWrappingMode=TextWrappingModes.Normal;recipeText.overflowMode=TextOverflowModes.Overflow;
        var tf=recipeText.GetComponent<ContentSizeFitter>()??recipeText.gameObject.AddComponent<ContentSizeFitter>();tf.verticalFit=ContentSizeFitter.FitMode.PreferredSize;details.content=tr;details.verticalScrollbar=detailBar;details.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        var controls=Rect("BattleControls",footer);At(controls,780,0,160,230);
        var bag=canvas.Find("BagButton").GetComponent<Button>();bag.transform.SetParent(controls,false);At(R(bag),0,18,144,64);ButtonText(bag,"가방",24);
        var end=canvas.Find("EndTurnButton").GetComponent<Button>();end.transform.SetParent(controls,false);At(R(end),0,-82,144,54);ButtonText(end,"턴 종료",24);
        var ui=footer.GetComponent<BattleMaterialsUI>()??footer.gameObject.AddComponent<BattleMaterialsUI>();ui.handContent=hand;ui.handScroll=handScroll;ui.handCount=label;ui.emptyHandHint=empty;ui.recipeText=recipeText;ui.recipeDetails=details;
        data.FindProperty("handDropArea").objectReferenceValue=viewport;data.ApplyModifiedPropertiesWithoutUndo();
        // TMP의 고정 글자 크기는 Inspector에서 유지한다.
        EditorUtility.SetDirty(battle);
    }
    static void EditPrefabs()
    {
        string path="Assets/Prefabs/TokenButton.prefab";var root=PrefabUtility.LoadPrefabContents(path);
        try{
            At(R(root),0,0,80,80);var icon=root.transform.Find("TokenIcon") as RectTransform;Stretch(icon);icon.offsetMin=new Vector2(4,4);icon.offsetMax=new Vector2(-4,-4);icon.GetComponent<Image>().raycastTarget=false;
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
        path="Assets/Prefabs/RecipeOption.prefab";root=PrefabUtility.LoadPrefabContents(path);
        try{
            At(R(root),0,0,148,150);var element=root.GetComponent<LayoutElement>();element.minWidth=element.preferredWidth=148;element.minHeight=element.preferredHeight=150;element.flexibleWidth=element.flexibleHeight=0;
            root.GetComponent<Image>().color=Color.clear;
            var icon=(root.transform.Find("PotionIcon") ?? root.transform.Find("IngredientIcon")) as RectTransform;At(icon,0,0,56,56);icon.anchorMin=icon.anchorMax=new Vector2(.5f,1);icon.anchoredPosition=new Vector2(0,-32);
            var text=root.transform.Find("PotionNameText").GetComponent<TMP_Text>();At(text.rectTransform,0,0,144,82);text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(.5f,1);text.rectTransform.anchoredPosition=new Vector2(0,-108);text.fontSize=20;text.enableAutoSizing=true;text.fontSizeMin=18;text.fontSizeMax=20;text.color=Ink;text.alignment=TextAlignmentOptions.Top;text.textWrappingMode=TextWrappingModes.Normal;
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static ScrollRect VerticalScroll(string name,Transform parent,float x,float y,float w,float h,out RectTransform viewport,out Scrollbar scrollbar)
    {
        var root=Rect(name,parent);At(root,x,y,w,h);var bg=root.gameObject.AddComponent<Image>();bg.color=Color.clear;bg.raycastTarget=true;
        var scroll=root.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;scroll.inertia=false;
        viewport=Rect("Viewport",root);Stretch(viewport);viewport.offsetMax=new Vector2(-18,0);var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport;
        var track=Panel("ScrollbarVertical",root,new Color32(20,32,32,220));var r=track.rectTransform;r.anchorMin=new Vector2(1,0);r.anchorMax=Vector2.one;r.pivot=new Vector2(1,.5f);r.offsetMin=new Vector2(-10,0);r.offsetMax=Vector2.zero;track.raycastTarget=true;
        scrollbar=track.gameObject.AddComponent<Scrollbar>();scrollbar.direction=Scrollbar.Direction.BottomToTop;
        var handle=Panel("Handle",track.transform,new Color32(139,158,147,255));Stretch(handle.rectTransform);handle.raycastTarget=true;scrollbar.handleRect=handle.rectTransform;scrollbar.targetGraphic=handle;scrollbar.size=.4f;
        return scroll;
    }
    static void StyleScrollbar(Scrollbar sb){var bg=sb.GetComponent<Image>();if(bg!=null)bg.color=new Color32(20,32,32,220);if(sb.targetGraphic!=null)sb.targetGraphic.color=new Color32(139,158,147,255);}
    static void ButtonText(Button b,string label,float size){foreach(var text in b.GetComponentsInChildren<TMP_Text>(true)){text.text=label;text.fontSize=size;text.enableAutoSizing=false;text.raycastTarget=false;}}
    static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return go.transform as RectTransform;}
    static Image Panel(string name,Transform parent,Color color){var im=Rect(name,parent).gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;return im;}
    static TMP_Text Text(string name,Transform parent,string value,float size,Color color){var text=Rect(name,parent).gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.text=value;text.fontSize=size;text.color=color;text.raycastTarget=false;text.alignment=TextAlignmentOptions.Center;return text;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
}
