using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 새 탐험 화면도 재생 전 Canvas에서 위치·크기·색을 편집할 수 있도록 저장한다.
public static class ForestExplorationInstaller
{
    private static readonly Color Ink = new Color32(239, 234, 219, 255);
    private static readonly Color Gold = new Color32(214, 189, 138, 255);
    private static readonly Color Slate = new Color32(25, 40, 44, 245);
    private static TMP_FontAsset font;
    [MenuItem("Tools/안개숲/7단계 숲 탐험 연결")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("재생을 중지해주세요.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        if (font == null) throw new InvalidOperationException("한글 글꼴을 찾지 못했습니다.");
        ConnectBattle();
        string path = "Assets/Scenes/" + ForestJourney.Scene + ".unity";
        Scene scene = System.IO.File.Exists(path) ? EditorSceneManager.OpenScene(path)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>() == null) BuildScene();
        foreach (var trail in UnityEngine.Object.FindObjectsByType<ForestTrailGraphic>(FindObjectsSortMode.None))
            if (trail.GetComponent<CanvasRenderer>() == null) trail.gameObject.AddComponent<CanvasRenderer>();
        if (!EditorSceneManager.SaveScene(scene, path)) throw new InvalidOperationException("탐험 씬을 저장하지 못했습니다.");
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == path)) scenes.Insert(Math.Min(3, scenes.Count), new EditorBuildSettingsScene(path, true));
        else foreach (var entry in scenes.Where(s => s.path == path)) entry.enabled = true;
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("PASS FOREST INSTALL: editable Exploration Canvas, result button, map journal and build scene connected");
    }
    private static void ConnectBattle()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var result = UnityEngine.Object.FindAnyObjectByType<BattleResultController>();
        var data = new SerializedObject(result);
        if (data.FindProperty("continueExplorationButton").objectReferenceValue == null)
        {
            var retry = (Button)data.FindProperty("retryButton").objectReferenceValue;
            var next = UnityEngine.Object.Instantiate(retry, retry.transform.parent);
            next.name = "ContinueExplorationButton"; next.onClick = new Button.ButtonClickedEvent();
            next.GetComponentInChildren<TMP_Text>(true).text = "보상 받기";
            next.gameObject.SetActive(false);
            data.FindProperty("continueExplorationButton").objectReferenceValue = next;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        var hud = UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();
        var battle = UnityEngine.Object.FindAnyObjectByType<BagController>();
        var battleData = new SerializedObject(battle);
        if (battleData.FindProperty("enemyNameText").objectReferenceValue == null)
        {
            var intent = (TMP_Text)battleData.FindProperty("enemyIntentText").objectReferenceValue;
            var enemyName = UnityEngine.Object.Instantiate(intent, intent.transform.parent);
            enemyName.name = "EnemyNameText"; enemyName.text = "숲의 멧돼지"; enemyName.fontSize = 23;
            enemyName.rectTransform.anchoredPosition += new Vector2(0, 58);
            enemyName.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 42);
            enemyName.raycastTarget = false;
            var tooltip = enemyName.GetComponent<EnemyTooltipTrigger>();
            if (tooltip != null) UnityEngine.Object.DestroyImmediate(tooltip);
            battleData.FindProperty("enemyNameText").objectReferenceValue = enemyName;
            battleData.ApplyModifiedPropertiesWithoutUndo();
        }
        var hudData = new SerializedObject(hud);
        var label = (TMP_Text)hudData.FindProperty("mapLocationText").objectReferenceValue;
        Place((RectTransform)label.transform.parent, 0, 0, 1, 1, 10, 10, -10, -10);
        Place(label.rectTransform, 0, 0, 1, 1, 22, 12, -22, -12);
        label.fontSize = 24; label.alignment = TextAlignmentOptions.TopLeft;
        label.text = "탐험 기록\n지나온 길과 현재 장소를 표시합니다.";
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    private static void BuildScene()
    {
        var cameraObject = new GameObject("Main Camera", typeof(Camera));
        cameraObject.tag = "MainCamera"; var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true; camera.transform.position = new Vector3(0, 0, -10);
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Slate;
        var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
        var eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        var background = Panel("ForestBackground", root.transform, Color.white);
        background.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Backgrounds/배경 초안.png").OfType<Sprite>().FirstOrDefault();
        Place(background.rectTransform, 0, 0, 1, 1, 0, 0, 0, 0);
        var shade = Panel("ForestShade", root.transform, new Color(.025f, .07f, .08f, .24f));
        Place(shade.rectTransform, 0, 0, 1, 1, 0, 0, 0, 0);
        var controller = Rect("ForestExploration", root.transform); Place(controller, 0, 0, 1, 1, 0, 0, 0, 0);
        var ui = controller.gameObject.AddComponent<ForestExplorationUI>(); var data = new SerializedObject(ui);
        var header = Panel("TopBar", controller, Slate); Place(header.rectTransform, 0, 1, 1, 1, 0, -88, 0, 0);
        var status = Label("PlayerStatus", header.transform, "체력 40 / 60     코인 0     전체 재료 10", 25);
        Place(status.rectTransform, 0, 0, .48f, 1, 32, 12, -12, -12); Bind(data, "statusText", status);
        var location = Label("CurrentPlace", header.transform, "안개숲 · 숲 입구", 28, Gold);
        Place(location.rectTransform, .48f, 0, .72f, 1, 12, 12, -12, -12); Bind(data, "locationText", location);
        var journal = Button("탐험 기록", header.transform, out _); Place((RectTransform)journal.transform, .72f, .16f, .82f, .84f, 0, 0, -10, 0); Bind(data,"journalButton",journal);
        var save = Button("저장", header.transform, out _); Place((RectTransform)save.transform, .82f, .16f, .90f, .84f, 0, 0, -10, 0); Bind(data,"saveButton",save);
        var title = Button("타이틀", header.transform, out _); Place((RectTransform)title.transform, .90f, .16f, 1, .84f, 0, 0, -24, 0); Bind(data,"titleButton",title);
        var progress = Label("ExplorationProgress", controller, "탐험 1 / 7", 32, Gold, TextAlignmentOptions.Center);
        Place(progress.rectTransform, .30f, 1, .70f, 1, 0, -157, 0, -101); Bind(data,"progressText",progress);
        var markers = data.FindProperty("roundMarkers"); markers.arraySize = 7;
        for(int i=0;i<7;i++)
        {
            var text=Label("Round"+(i+1),controller,(i+1).ToString(),24,Ink,TextAlignmentOptions.Center);
            Place(text.rectTransform,.34f+i*.045f,1,.375f+i*.045f,1,0,-207,0,-164);
            markers.GetArrayElementAtIndex(i).objectReferenceValue=text;
        }
        var paths = Rect("ForestPaths",controller); Place(paths,0,.18f,1,.80f,0,0,0,0); Bind(data,"pathsRoot",paths.gameObject);
        var trailRoot=Rect("TemporaryTrails",paths); Place(trailRoot,0,0,1,1,0,0,0,0);
        var trails=trailRoot.gameObject.AddComponent<ForestTrailGraphic>();trails.raycastTarget=false;Bind(data,"trails",trails);
        var choices=data.FindProperty("routeChoices");choices.arraySize=3;
        for(int i=0;i<3;i++)
        {
            var b=Button("",paths,out var unused);UnityEngine.Object.DestroyImmediate(unused.gameObject);
            b.name="PathChoice"+(i+1);var r=(RectTransform)b.transform;r.anchorMin=r.anchorMax=new Vector2(.20f+.30f*i,.65f);r.sizeDelta=new Vector2(450,190);
            b.GetComponent<Image>().color=new Color(.06f,.12f,.13f,.42f);
            var heading=Label("PathTitle",r,"숲속의 길",30,Gold,TextAlignmentOptions.Center);
            Place(heading.rectTransform,0,.49f,1,1,12,0,-12,-12);
            var detail=Label("PathKind",r,"일반 전투 · 덤불길",23,Ink,TextAlignmentOptions.Center);
            Place(detail.rectTransform,0,.08f,1,.49f,12,0,-12,0);
            var choice=r.gameObject.AddComponent<ForestRouteChoice>();var fields=new SerializedObject(choice);
            Bind(fields,"button",b);Bind(fields,"titleText",heading);Bind(fields,"detailText",detail);fields.ApplyModifiedPropertiesWithoutUndo();
            choices.GetArrayElementAtIndex(i).objectReferenceValue=choice;
        }
        var current=Label("CurrentPosition",paths,"현재 위치",23,Gold,TextAlignmentOptions.Center);
        Place(current.rectTransform,.40f,0,.60f,0,0,-8,0,30);
        var descriptionPanel=Panel("PathCluePanel",controller,new Color(.05f,.11f,.12f,.86f));
        Place(descriptionPanel.rectTransform,.15f,0,.85f,0,0,48,0,175);
        var description=Label("PathClue",descriptionPanel.transform,"길 위에 마우스를 올려 흔적을 살펴보세요.\n길을 선택하면 다음 장소로 전진합니다.",25,Ink,TextAlignmentOptions.Center);
        Place(description.rectTransform,0,0,1,1,24,12,-24,-12);Bind(data,"descriptionText",description);
        var feedback=Label("Feedback",controller,"길과 보상 선택 시 진행을 자동으로 저장합니다.",20,new Color32(203,211,204,255),TextAlignmentOptions.Center);
        Place(feedback.rectTransform,.10f,0,.90f,0,0,8,0,42);Bind(data,"feedbackText",feedback);
        var site=Panel("EncounterWindow",controller,new Color(.065f,.115f,.13f,.97f));
        Place(site.rectTransform,.12f,.17f,.88f,.79f,0,0,0,0);Bind(data,"siteRoot",site.gameObject);
        var siteTitle=Label("EncounterTitle",site.transform,"발견한 장소",39,Gold,TextAlignmentOptions.Center);
        Place(siteTitle.rectTransform,0,1,1,1,40,-110,-40,-28);Bind(data,"siteTitle",siteTitle);
        var siteBody=Label("EncounterDescription",site.transform,"장소의 설명과 선택 결과를 표시합니다.",26,Ink,TextAlignmentOptions.Center);
        Place(siteBody.rectTransform,.04f,.44f,.96f,.80f,20,0,-20,0);Bind(data,"siteDescription",siteBody);
        var actions=data.FindProperty("actionButtons");var labels=data.FindProperty("actionLabels");actions.arraySize=labels.arraySize=3;
        for(int i=0;i<3;i++)
        {
            var b=Button("선택 "+(i+1),site.transform,out var label);label.fontSize=24;
            Place((RectTransform)b.transform,.045f+i*.31f,.21f,.335f+i*.31f,.43f,0,0,0,0);
            actions.GetArrayElementAtIndex(i).objectReferenceValue=b;labels.GetArrayElementAtIndex(i).objectReferenceValue=label;
        }
        var more=Button("다음 길로",site.transform,out var moreLabel);Place((RectTransform)more.transform,.30f,.045f,.70f,.16f,0,0,0,0);
        Bind(data,"continueButton",more);Bind(data,"continueLabel",moreLabel);
        var journalShade=Panel("JournalOverlay",controller,new Color(.015f,.035f,.04f,.92f));journalShade.raycastTarget=true;
        Place(journalShade.rectTransform,0,0,1,1,0,0,0,0);Bind(data,"journalRoot",journalShade.gameObject);
        var journalWindow=Panel("JournalWindow",journalShade.transform,Slate);Place(journalWindow.rectTransform,.12f,.08f,.88f,.92f,0,0,0,0);
        var journalTitle=Label("JournalTitle",journalWindow.transform,"지나온 숲길",36,Gold);
        Place(journalTitle.rectTransform,0,1,1,1,34,-83,-200,-20);
        var close=Button("닫기",journalWindow.transform,out _);Place((RectTransform)close.transform,1,1,1,1,-160,-76,-24,-22);Bind(data,"closeJournalButton",close);
        var record=Label("JourneyEntries",journalWindow.transform,"탐험 기록을 표시합니다.",25);
        Place(record.rectTransform,0,0,1,1,38,28,-38,-100);
        record.alignment=TextAlignmentOptions.TopLeft;record.enableAutoSizing=true;record.fontSizeMin=18;record.fontSizeMax=25;
        Bind(data,"journalText",record);
        var mist=Panel("MistCurtain",controller,new Color(.49f,.62f,.65f,1));Place(mist.rectTransform,0,0,1,1,0,0,0,0);
        var visibility=mist.gameObject.AddComponent<CanvasGroup>();visibility.alpha=0;visibility.blocksRaycasts=false;Bind(data,"mist",visibility);
        data.ApplyModifiedPropertiesWithoutUndo();site.gameObject.SetActive(false);journalShade.gameObject.SetActive(false);
    }
    private static void Bind(SerializedObject owner,string field,UnityEngine.Object value) { owner.FindProperty(field).objectReferenceValue=value; }
    private static RectTransform Rect(string name,Transform parent)
    { var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return go.GetComponent<RectTransform>(); }
    private static Image Panel(string name,Transform parent,Color color)
    { var r=Rect(name,parent);var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image; }
    private static TMP_Text Label(string name,Transform parent,string value,int size,Color? color=null,TextAlignmentOptions alignment=TextAlignmentOptions.Left)
    {
        var r=Rect(name,parent);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=color??Ink;
        t.alignment=alignment;t.raycastTarget=false;t.margin=Vector4.zero;return t;
    }
    private static Button Button(string value,Transform parent,out TMP_Text label)
    {
        var image=Panel(value+"Button",parent,new Color32(61,78,79,255));image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var colors=button.colors;colors.highlightedColor=new Color(1,.93f,.76f,1);colors.pressedColor=new Color(.75f,.85f,.91f,1);button.colors=colors;
        label=Label("Text",image.transform,value,24,Ink,TextAlignmentOptions.Center);Place(label.rectTransform,0,0,1,1,12,8,-12,-8);return button;
    }
    private static void Place(RectTransform r,float ax,float ay,float bx,float by,float left,float bottom,float right,float top)
    { r.anchorMin=new Vector2(ax,ay);r.anchorMax=new Vector2(bx,by);r.pivot=new Vector2(.5f,.5f);r.offsetMin=new Vector2(left,bottom);r.offsetMax=new Vector2(right,top);r.localScale=Vector3.one; }
}
