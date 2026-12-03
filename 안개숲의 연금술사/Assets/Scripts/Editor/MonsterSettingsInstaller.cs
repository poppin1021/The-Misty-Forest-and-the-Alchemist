using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

// 편집 시 한 번 실행해 UI를 씬에 저장한다. 런타임에는 창을 생성하지 않는다.
public static class MonsterSettingsInstaller
{
    static TMP_FontAsset font;
    static readonly Color Ink = new Color32(239,234,219,255);
    static readonly Color Gold = new Color32(214,189,138,255);
    [MenuItem("Tools/안개숲/임시 몬스터와 타이틀 설정 연결")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("재생을 중지해주세요.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        if(font==null)throw new InvalidOperationException("한글 글꼴을 찾지 못했습니다.");
        ImportSprites(); ConnectBattle(); BuildSettings(); AssetDatabase.SaveAssets();
        Debug.Log("PASS MONSTER SETTINGS INSTALL: four new enemy artworks plus tutorial boar and editable Title SettingsPanel connected");
    }
    static void ImportSprites() => ForestEnemyArtInstaller.ImportSprites();
    static void ConnectBattle() => ForestEnemyArtInstaller.ConnectBattle();
    static void BuildSettings()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        var menu=UnityEngine.Object.FindAnyObjectByType<TitleMenuController>();
        var existing=UnityEngine.Object.FindAnyObjectByType<TitleSettingsUI>();
        if(existing!=null)return;
        var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(b=>b.name=="SettingButton");
        var canvas=button.GetComponentInParent<Canvas>().rootCanvas;
        var ui=menu.gameObject.AddComponent<TitleSettingsUI>();var fields=new SerializedObject(ui);
        var titlePanel=(GameObject)new SerializedObject(menu).FindProperty("titlePanel").objectReferenceValue;
        var menuInput=titlePanel.GetComponent<CanvasGroup>()??titlePanel.AddComponent<CanvasGroup>();
        Bind(fields,"titleMenuInput",menuInput);
        var overlay=Panel("SettingsPanel",canvas.transform,new Color(.015f,.025f,.035f,.78f));Stretch(overlay.rectTransform);overlay.raycastTarget=true;
        var window=Panel("SettingsWindow",overlay.transform,new Color32(30,44,47,255));Place(window.rectTransform,0,0,1040,730);
        var heading=Text("SettingsTitle",window.transform,"설정",44,Gold);Place(heading.rectTransform,0,286,900,70);
        var label=Text("AudioLabel",window.transform,"전체 음량",30,Ink);Place(label.rectTransform,-300,165,250,52);
        var resources=new DefaultControls.Resources{standard=Skin("UISprite"),background=Skin("Background"),knob=Skin("Knob"),checkmark=Skin("Checkmark")};
        var volumeRoot=DefaultControls.CreateSlider(resources);volumeRoot.name="MasterVolumeSlider";volumeRoot.transform.SetParent(window.transform,false);
        var volume=volumeRoot.GetComponent<Slider>();Place((RectTransform)volumeRoot.transform,70,165,480,42);volume.value=1f;
        volume.fillRect.GetComponent<Image>().color=Gold;volume.targetGraphic.color=Ink;
        var volumeValue=Text("VolumeValue",window.transform,"100%",28,Ink);Place(volumeValue.rectTransform,390,165,120,52);
        var screenLabel=Text("ScreenLabel",window.transform,"화면 모드",30,Ink);Place(screenLabel.rectTransform,-300,48,250,52);
        var toggleRoot=DefaultControls.CreateToggle(resources);toggleRoot.name="FullscreenToggle";toggleRoot.transform.SetParent(window.transform,false);
        var toggle=toggleRoot.GetComponent<Toggle>();Place((RectTransform)toggleRoot.transform,120,48,540,54);
        var legacy=toggleRoot.GetComponentInChildren<UnityEngine.UI.Text>();UnityEngine.Object.DestroyImmediate(legacy.gameObject);
        var toggleLabel=Text("FullscreenLabel",toggleRoot.transform,"전체 화면",28,Ink);Place(toggleLabel.rectTransform,0,0,380,52);
        var box=toggle.graphic.transform.parent.GetComponent<RectTransform>();Place(box,-240,0,38,38);
        Stretch(toggle.graphic.rectTransform);toggle.graphic.color=Gold;toggle.isOn=true;
        var resolutionLabel=Text("ResolutionLabel",window.transform,"해상도",30,Ink);Place(resolutionLabel.rectTransform,-300,-70,250,52);
        var dropRoot=TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources{standard=Skin("UISprite"),background=Skin("Background"),checkmark=Skin("Checkmark"),dropdown=Skin("DropdownArrow"),mask=Skin("UIMask")});
        dropRoot.name="ResolutionDropdown";dropRoot.transform.SetParent(window.transform,false);Place((RectTransform)dropRoot.transform,120,-70,540,60);
        var drop=dropRoot.GetComponent<TMP_Dropdown>();drop.options=new System.Collections.Generic.List<TMP_Dropdown.OptionData>{new TMP_Dropdown.OptionData("1920 × 1080")};
        foreach(var text in dropRoot.GetComponentsInChildren<TMP_Text>(true)){text.font=font;text.fontSize=27;text.color=new Color32(30,40,42,255);}
        drop.template.sizeDelta=new Vector2(0,220);drop.itemText.rectTransform.parent.GetComponent<RectTransform>().sizeDelta=new Vector2(0,48);
        var note=Text("SettingsMessage",window.transform,"적용을 누르면 다음 실행에도 설정이 유지됩니다.",23,Ink);Place(note.rectTransform,0,-192,930,78);
        var defaults=Button("DefaultsButton",window.transform,"기본값");Place((RectTransform)defaults.transform,-310,-289,260,64);
        var close=Button("CloseSettingsButton",window.transform,"닫기");Place((RectTransform)close.transform,0,-289,260,64);
        var apply=Button("ApplySettingsButton",window.transform,"적용");Place((RectTransform)apply.transform,310,-289,260,64);
        Bind(fields,"settingsPanel",overlay.gameObject);Bind(fields,"masterVolume",volume);Bind(fields,"volumeValue",volumeValue);
        Bind(fields,"fullscreen",toggle);Bind(fields,"resolution",drop);Bind(fields,"messageText",note);
        Bind(fields,"closeButton",close);Bind(fields,"applyButton",apply);Bind(fields,"defaultsButton",defaults);fields.ApplyModifiedPropertiesWithoutUndo();
        button.onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(button.onClick,ui.Open);
        overlay.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    static Sprite Skin(string name)=>AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/"+name+".psd");
    static void Bind(SerializedObject o,string field,UnityEngine.Object value)=>o.FindProperty(field).objectReferenceValue=value;
    static RectTransform Rect(string name,Transform parent)
    {var o=new GameObject(name,typeof(RectTransform));o.layer=5;o.transform.SetParent(parent,false);return o.GetComponent<RectTransform>();}
    static Image Panel(string name,Transform parent,Color color)
    {var r=Rect(name,parent);var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
    static TMP_Text Text(string name,Transform parent,string value,int size,Color color)
    {var r=Rect(name,parent);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static Button Button(string name,Transform parent,string value)
    {var image=Panel(name,parent,new Color32(62,79,79,255));image.raycastTarget=true;var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;var text=Text("Label",image.transform,value,29,Ink);Stretch(text.rectTransform);return b;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
    static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
