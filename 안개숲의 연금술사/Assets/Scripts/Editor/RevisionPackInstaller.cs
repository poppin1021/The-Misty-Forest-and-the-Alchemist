using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class RevisionPackInstaller
{
    const string Icons="Assets/Art/UI/StatusIcons/Status_";
    static TMP_FontAsset font;
    static Color Ivory=new Color32(232,225,207,255);
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string n,UnityEngine.Object value){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    static Sprite Icon(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Icons+name+".png");
    [MenuItem("Tools/안개숲/새 상태 아이콘과 설정 메뉴 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        foreach(var file in Directory.GetFiles("Assets/Art/UI/StatusIcons","*.png")){
            var imp=(TextureImporter)AssetImporter.GetAtPath(file);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
        }
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
        var status=canvas.GetComponentInChildren<CombatStatusUI>(true);var slots=new SerializedObject(status).FindProperty("slots");
        for(int i=0;i<slots.arraySize;i++){
            var slot=slots.GetArrayElementAtIndex(i);var root=(GameObject)slot.FindPropertyRelative("root").objectReferenceValue;
            string name=((CombatMark)slot.FindPropertyRelative("key").enumValueIndex).ToString();var image=root.transform.Find("Icon").GetComponent<Image>();image.sprite=Icon(name);image.color=Color.white;image.preserveAspect=true;
        }
        var intent=canvas.GetComponentInChildren<EnemyIntentUI>(true);
        foreach(var pair in new[]{new[]{"attackSprite","Attack"},new[]{"preparationSprite","Preparation"},new[]{"shieldSprite","Armor"},new[]{"weakSprite","Weak"},new[]{"strengthSprite","Strength"},new[]{"bleedSprite","Bleed"},new[]{"corruptionSprite","Corruption"},new[]{"attackBleedSprite","AttackBleed"},new[]{"attackWeakSprite","AttackWeak"},new[]{"attackCorruptionSprite","AttackCorruption"},new[]{"attackStrengthSprite","AttackStrength"}})Bind(intent,pair[0],Icon(pair[1]));
        Pause(canvas);HideLabels(canvas);
        var b=UnityEngine.Object.FindAnyObjectByType<BagController>();var data=new SerializedObject(b);var hp=data.FindProperty("playerHP");if(hp!=null)hp.intValue=60;var enemy=data.FindProperty("enemyMaxHP");if(enemy!=null)enemy.intValue=33;data.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");HideLabels(UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        string path="Assets/Prefabs/TokenButton.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
        try{var locked=prefab.GetComponentsInChildren<Image>(true).First(x=>x.name=="LockedIcon");locked.sprite=Icon("Corruption");PrefabUtility.SaveAsPrefabAsset(prefab,path);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
        AssetDatabase.SaveAssets();Debug.Log("PASS REVISION PACK INSTALL: map labels removed, dedicated status/intent glyphs, pause settings and speed, editable shared window frames");
    }
    static void HideLabels(Canvas canvas)
    {
        foreach(var map in canvas.GetComponentsInChildren<HorizontalForestMapUI>(true)){
            var labels=new SerializedObject(map).FindProperty("columnLabels");for(int i=0;i<labels.arraySize;i++){var t=labels.GetArrayElementAtIndex(i).objectReferenceValue as TMP_Text;if(t!=null)t.gameObject.SetActive(false);}
        }
    }
    static void Pause(Canvas canvas)
    {
        var pause=UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();var panel=Ref<GameObject>(pause,"pausePanel");var status=Ref<TMP_Text>(pause,"pauseStatusText");var window=status.transform.parent as RectTransform;
        At(window,0,0,700,600);Bind(pause,"pauseWindow",window.gameObject);var windowImage=window.GetComponent<Image>();windowImage.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ForestTheme/Panel_Leather.png");windowImage.type=Image.Type.Sliced;windowImage.color=Color.white;
        var shade=panel.GetComponent<Image>();shade.sprite=null;shade.type=Image.Type.Simple;shade.color=new Color32(3,8,11,170);
        Button FindButton(string method)=>window.GetComponentsInChildren<Button>(true).First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i)==pause&&b.onClick.GetPersistentMethodName(i)==method));
        var resume=FindButton("ResumeGame");var save=window.GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name=="SettingsButton")??FindButton("SaveGame");var leave=FindButton("SaveAndReturnToTitle");
        for(int i=save.onClick.GetPersistentEventCount()-1;i>=0;i--)UnityEventTools.RemovePersistentListener(save.onClick,i);UnityEventTools.AddPersistentListener(save.onClick,pause.OpenSettings);save.name="SettingsButton";
        SetupButton(resume,"계속하기",0,100,420,70);SetupButton(save,"설정",0,0,420,70);SetupButton(leave,"저장 후 타이틀로",0,-100,420,70);
        foreach(var t in window.GetComponentsInChildren<TMP_Text>(true))if(t.GetComponentInParent<Button>()==null&&t!=status&&t.name.Contains("Title")){At(t.rectTransform,0,220,620,70);t.color=Ivory;}
        At(status.rectTransform,0,-225,620,70);status.color=Ivory;
        var speed=window.GetComponentInChildren<BattleSpeedControl>(true);
        if(speed==null)speed=panel.GetComponentInChildren<BattleSpeedControl>(true);
        if(speed==null)throw new Exception("연출 속도 컨트롤이 없습니다.");
        // 기존 드롭다운을 새 설정 창으로 옮겨 연결을 유지한다.
        var old=panel.transform.Find("PauseSettingsWindow");if(old!=null){speed.transform.SetParent(panel.transform,false);UnityEngine.Object.DestroyImmediate(old.gameObject);}
        var settings=Panel("PauseSettingsWindow",panel.transform);At(settings.rectTransform,0,0,820,620);
        var ui=settings.gameObject.AddComponent<PauseSettingsUI>();Bind(pause,"settingsUI",ui);
        var title=Text("SettingsTitle",settings.transform,"설정",36);At(title.rectTransform,0,245,720,64);
        var volumeLabel=Text("VolumeLabel",settings.transform,"전체 음량",27);At(volumeLabel.rectTransform,-235,155,220,48);
        var sliderRoot=Rect("VolumeSlider",settings.transform);At(sliderRoot,65,155,440,40);var slider=sliderRoot.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;
        var track=Rect("Track",sliderRoot);At(track,0,0,440,10);var trackImage=track.gameObject.AddComponent<Image>();trackImage.color=new Color32(92,87,81,255);trackImage.raycastTarget=false;
        var fill=Rect("Fill",track);Stretch(fill);var fillImage=fill.gameObject.AddComponent<Image>();fillImage.color=new Color32(140,159,158,255);fillImage.raycastTarget=false;slider.fillRect=fill;
        var handleArea=Rect("HandleArea",sliderRoot);Stretch(handleArea);var handle=Rect("Handle",handleArea);At(handle,0,0,24,32);var handleImage=handle.gameObject.AddComponent<Image>();handleImage.color=new Color32(191,174,143,255);slider.handleRect=handle;slider.targetGraphic=handleImage;handle.anchorMin=new Vector2(handle.anchorMin.x,0);handle.anchorMax=new Vector2(handle.anchorMax.x,1);handle.sizeDelta=new Vector2(24,-8);
        ui.volume=slider;ui.volumeText=Text("VolumeValue",settings.transform,"100%",25);At(ui.volumeText.rectTransform,335,155,100,48);
        speed.transform.SetParent(settings.transform,false);At(speed.transform as RectTransform,0,-38,700,240);
        speed.GetComponent<Image>().sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ForestTheme/Panel_Leather.png");speed.GetComponent<Image>().type=Image.Type.Sliced;speed.GetComponent<Image>().color=Color.white;
        var speedTitle=speed.transform.Find("SpeedTitle").GetComponent<TMP_Text>();speedTitle.text="연출 속도";At(speedTitle.rectTransform,0,85,640,45);speedTitle.color=Ivory;
        At(speed.dropdown.transform as RectTransform,0,15,560,58);var dropImage=speed.dropdown.GetComponent<Image>();dropImage.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ForestTheme/Panel_Paper.png");dropImage.type=Image.Type.Sliced;dropImage.color=Color.white;
        var caption=speed.dropdown.captionText;Stretch(caption.rectTransform);caption.rectTransform.offsetMin=new Vector2(30,8);caption.rectTransform.offsetMax=new Vector2(-48,-8);caption.fontSize=24;caption.enableAutoSizing=true;caption.fontSizeMin=20;caption.fontSizeMax=24;caption.alignment=TextAlignmentOptions.MidlineLeft;
        At(speed.message.rectTransform,0,-75,640,60);speed.message.color=Ivory;ui.message=speed.message;
        var back=Button("BackToPause",settings.transform,"돌아가기",0,-245,420,64);UnityEventTools.AddPersistentListener(back.onClick,pause.CloseSettings);settings.gameObject.SetActive(false);
    }
    static void SetupButton(Button b,string title,float x,float y,float w,float h){At(b.transform as RectTransform,x,y,w,h);foreach(var t in b.GetComponentsInChildren<TMP_Text>(true)){t.text=title;t.color=Ivory;t.fontSize=27;t.enableAutoSizing=true;t.fontSizeMin=22;t.fontSizeMax=27;}}
    static Button Button(string n,Transform p,string title,float x,float y,float w,float h){var panel=Panel(n,p);At(panel.rectTransform,x,y,w,h);panel.raycastTarget=true;var b=panel.gameObject.AddComponent<Button>();b.targetGraphic=panel;panel.gameObject.AddComponent<GameButtonSound>();var text=Text("Label",panel.transform,title,27);Stretch(text.rectTransform);return b;}
    static Image Panel(string n,Transform p){var r=Rect(n,p);var im=r.gameObject.AddComponent<Image>();im.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ForestTheme/Panel_Leather.png");im.type=Image.Type.Sliced;im.color=Color.white;im.raycastTarget=false;return im;}
    static TMP_Text Text(string n,Transform p,string value,int size){var r=Rect(n,p);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.text=value;t.color=Ivory;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static RectTransform Rect(string n,Transform p){var go=new GameObject(n,typeof(RectTransform));go.layer=5;go.transform.SetParent(p,false);return go.transform as RectTransform;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
}
