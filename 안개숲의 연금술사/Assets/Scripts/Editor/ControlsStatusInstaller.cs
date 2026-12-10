using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ControlsStatusInstaller
{
    const string PrefabPath="Assets/Prefabs/ControlBindingsPanel.prefab";
    [MenuItem("Tools/안개숲/조작키 설정 패널과 단축키 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        var title=UnityEngine.Object.FindAnyObjectByType<TitleSettingsUI>();var fields=new SerializedObject(title);
        var template=(Button)fields.FindProperty("applyButton").objectReferenceValue;var note=(TMP_Text)fields.FindProperty("messageText").objectReferenceValue;
        var canvas=note.GetComponentInParent<Canvas>().rootCanvas;var style=note.transform.parent.GetComponent<Image>();
        if(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)==null)BuildPrefab(canvas.transform,template,note,style);
        var titlePanel=Instance(canvas.transform);var open=FindOrButton("OpenControlsButton",note.transform.parent,template,"조작키 설정");At(open.transform,0,-277,360,52);At(note.transform,0,-214,930,46);note.fontSize=20;
        fields.FindProperty("controlsButton").objectReferenceValue=open;fields.FindProperty("controlsPanel").objectReferenceValue=titlePanel;fields.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(title);Save(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();var hud=UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();var relics=UnityEngine.Object.FindAnyObjectByType<RelicCollectionUI>();canvas=relics.closeButton.GetComponentInParent<Canvas>().rootCanvas;
        var controls=Instance(canvas.transform);var settings=UnityEngine.Object.FindObjectsByType<PauseSettingsUI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
        var close=settings.transform.Find("CloseSettingsButton")?.GetComponent<Button>()??settings.GetComponentInChildren<Button>(true);
        if(close==null)throw new Exception("전투 설정의 닫기 버튼을 확인해주세요.");
        settings.controlsButton=FindOrButton("OpenControlsButton",settings.transform,close,"조작키 설정");At(settings.controlsButton.transform,0,-180,360,50);settings.controlsPanel=controls;
        var speed=settings.GetComponentInChildren<BattleSpeedControl>(true);if(speed!=null)At(speed.transform,0,-20,700,220);
        EditorUtility.SetDirty(settings);var keys=canvas.GetComponent<GameHotkeys>()??canvas.gameObject.AddComponent<GameHotkeys>();keys.battle=battle;keys.hud=hud;keys.relics=relics;EditorUtility.SetDirty(keys);Save(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");
        var owner=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();relics=UnityEngine.Object.FindAnyObjectByType<RelicCollectionUI>();canvas=relics.closeButton.GetComponentInParent<Canvas>().rootCanvas;
        keys=canvas.GetComponent<GameHotkeys>()??canvas.gameObject.AddComponent<GameHotkeys>();keys.exploration=owner;keys.relics=relics;keys.tea=UnityEngine.Object.FindObjectsByType<TeaBrewingUI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();EditorUtility.SetDirty(keys);Save(scene);
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS CONTROLS INSTALL: shared editable seven-row prefab, Title and Battle settings entries, native Battle/Exploration hotkey dispatchers");
    }
    static void BuildPrefab(Transform parent,Button button,TMP_Text text,Image style)
    {
        var root=Panel("ControlBindingsPanel",parent,null,new Color(0,0,0,.74f));var r=(RectTransform)root.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
        var ui=root.AddComponent<ControlBindingsUI>();var window=Panel("ControlsWindow",root.transform,style,new Color(.17f,.16f,.15f,1));At(window.transform,0,0,1000,820);
        Text("ControlsTitle",window.transform,text,"조작키 설정",36,0,353,900,56);
        Text("ControlsGuide",window.transform,text,"항목을 누르고 키 하나를 입력하세요. 중복 키는 사용할 수 없습니다.",22,0,296,920,50);
        ui.rows=GameKeyBindings.All.Select((action,i)=>{
            var row=new GameObject("Binding_"+action,typeof(RectTransform));row.layer=parent.gameObject.layer;row.transform.SetParent(window.transform,false);At(row.transform,0,220-i*66,880,56);
            var label=Text("ActionName",row.transform,text,GameKeyBindings.Name(action),26,-190,0,450,54);label.alignment=TextAlignmentOptions.MidlineLeft;
            var key=FindOrButton("BindKeyButton",row.transform,button,GameKeyBindings.KeyName(GameKeyBindings.Defaults().Get(action)));At(key.transform,270,0,270,54);
            return new ControlBindingsUI.Row{action=action,label=label,button=key,keyText=key.GetComponentInChildren<TMP_Text>(true)};
        }).ToArray();
        ui.message=Text("ControlsMessage",window.transform,text,"변경 후 적용해야 저장됩니다.",21,0,-235,920,60);
        Text("FixedEscapeInfo",window.transform,text,"Esc: 창 닫기 / 일시정지 (고정)",20,0,-284,920,34);
        ui.defaultsButton=FindOrButton("DefaultControlsButton",window.transform,button,"기본값");At(ui.defaultsButton.transform,-300,-345,250,58);
        ui.cancelButton=FindOrButton("CancelControlsButton",window.transform,button,"취소");At(ui.cancelButton.transform,0,-345,250,58);
        ui.applyButton=FindOrButton("ApplyControlsButton",window.transform,button,"적용하고 닫기");At(ui.applyButton.transform,300,-345,250,58);
        root.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);UnityEngine.Object.DestroyImmediate(root);
    }
    static ControlBindingsUI Instance(Transform parent){var ui=parent.GetComponentInChildren<ControlBindingsUI>(true);if(ui!=null)return ui;var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath),parent);root.name="ControlBindingsPanel";root.SetActive(false);return root.GetComponent<ControlBindingsUI>();}
    static void Save(Scene scene){EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("씬 저장 실패");}
    static GameObject Panel(string name,Transform parent,Image source,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var im=go.GetComponent<Image>();if(source!=null){im.sprite=source.sprite;im.type=source.type;im.color=source.color;}else im.color=color;return go;}
    static TMP_Text Text(string name,Transform parent,TMP_Text source,string value,float size,float x,float y,float w,float h){var t=UnityEngine.Object.Instantiate(source,parent,false);t.name=name;t.text=value;t.fontSize=size;t.enableAutoSizing=false;t.color=new Color(.93f,.90f,.82f,1);t.alignment=TextAlignmentOptions.Center;t.margin=Vector4.zero;t.raycastTarget=false;At(t.transform,x,y,w,h);return t;}
    static Button FindOrButton(string name,Transform parent,Button source,string label){var child=parent.Find(name);if(child!=null)return child.GetComponent<Button>();var b=UnityEngine.Object.Instantiate(source,parent,false);b.name=name;b.onClick=new Button.ButtonClickedEvent();b.interactable=true;b.gameObject.SetActive(true);var t=b.GetComponentInChildren<TMP_Text>(true);t.text=label;t.fontSize=24;t.enableAutoSizing=false;t.raycastTarget=false;return b;}
    static void At(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
