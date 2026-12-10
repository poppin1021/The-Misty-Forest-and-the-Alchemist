using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class DifficultyInstaller
{
    [MenuItem("Tools/안개숲/노말 하드 난이도 선택 창 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        var slots=UnityEngine.Object.FindObjectsByType<SaveSlotController>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
        var fields=new SerializedObject(slots);
        var message=(TMP_Text)fields.FindProperty("deleteMessageText").objectReferenceValue;
        var sourceButton=(Button)fields.FindProperty("confirmDeleteButton").objectReferenceValue;
        var sourcePanel=(GameObject)fields.FindProperty("deleteConfirmPanel").objectReferenceValue;
        var canvas=message.GetComponentInParent<Canvas>().rootCanvas;
        var ui=canvas.GetComponentInChildren<DifficultySelectUI>(true);
        if(ui==null){
            var backdrop=Panel("DifficultySelectPanel",canvas.transform,null,new Color(0,0,0,.7f));var rr=(RectTransform)backdrop.transform;rr.anchorMin=Vector2.zero;rr.anchorMax=Vector2.one;rr.offsetMin=rr.offsetMax=Vector2.zero;
            ui=backdrop.AddComponent<DifficultySelectUI>();
            var style=sourcePanel.GetComponentsInChildren<Image>(true).FirstOrDefault(i=>i.sprite!=null);
            var window=Panel("DifficultyWindow",backdrop.transform,style,new Color(.17f,.16f,.15f,1));At(window.transform,0,0,960,620);
            ui.titleText=Text("DifficultyTitle",window.transform,message,"난이도 선택",36,0,258,850,58);
            Text("DifficultyGuide",window.transform,message,"탐험 도중에는 난이도를 바꿀 수 없습니다.",22,0,202,850,42);
            var normal=Panel("NormalCard",window.transform,style,new Color(.18f,.18f,.16f,1));At(normal.transform,-215,5,390,330);
            Text("NormalTitle",normal.transform,message,"노말",32,0,120,330,50);
            Text("NormalDescription",normal.transform,message,"적 체력 10% 감소\n적 공격 피해 15% 감소\n기본 공격 패턴 유지",24,0,32,340,140);
            ui.normalButton=ButtonCopy("StartNormalButton",normal.transform,sourceButton,"노말로 시작",0,-123,330,60);ui.normalButtonText=ui.normalButton.GetComponentInChildren<TMP_Text>(true);
            var hard=Panel("HardCard",window.transform,style,new Color(.18f,.17f,.16f,1));At(hard.transform,215,5,390,330);
            Text("HardTitle",hard.transform,message,"하드",32,0,120,330,50);
            Text("HardDescription",hard.transform,message,"현재와 같은 난이도\n적 체력·피해 100%\n기본 공격 패턴 유지",24,0,32,340,140);
            ui.hardLockText=Text("HardLockText",hard.transform,message,"노말 모드 클리어 후 해금",20,0,-68,345,34);ui.hardLockText.color=new Color(.75f,.66f,.48f,1);
            ui.hardButton=ButtonCopy("StartHardButton",hard.transform,sourceButton,"잠김",0,-123,330,60);ui.hardButtonText=ui.hardButton.GetComponentInChildren<TMP_Text>(true);
            ui.errorText=Text("DifficultyError",window.transform,message,"",20,0,-195,850,42);ui.errorText.color=new Color(1,.65f,.55f,1);
            ui.cancelButton=ButtonCopy("CancelDifficultyButton",window.transform,sourceButton,"돌아가기",0,-255,240,52);
        }
        fields.FindProperty("difficultyUI").objectReferenceValue=ui;fields.ApplyModifiedPropertiesWithoutUndo();
        ui.gameObject.SetActive(false);EditorUtility.SetDirty(ui);EditorUtility.SetDirty(slots);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var hud=UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();var hudFields=new SerializedObject(hud);var location=(TMP_Text)hudFields.FindProperty("locationText").objectReferenceValue;
        location.enableAutoSizing=true;location.fontSizeMin=18;location.fontSizeMax=location.fontSize;EditorUtility.SetDirty(location);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS DIFFICULTY INSTALL: editable Title Canvas selection with normal/hard cards, lock, cancel, error and saved slot binding; battle label autosize");
    }
    static GameObject Panel(string name,Transform parent,Image source,Color fallback){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var im=go.GetComponent<Image>();if(source!=null){im.sprite=source.sprite;im.type=source.type;im.color=source.color;}else im.color=fallback;return go;}
    static TMP_Text Text(string name,Transform parent,TMP_Text template,string value,float size,float x,float y,float w,float h){var t=UnityEngine.Object.Instantiate(template,parent,false);t.name=name;t.text=value;t.fontSize=size;t.enableAutoSizing=false;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.margin=Vector4.zero;t.color=new Color(.93f,.89f,.8f,1);At(t.transform,x,y,w,h);return t;}
    static Button ButtonCopy(string name,Transform parent,Button source,string label,float x,float y,float w,float h){var b=UnityEngine.Object.Instantiate(source,parent,false);b.name=name;b.onClick=new Button.ButtonClickedEvent();b.interactable=true;b.gameObject.SetActive(true);var text=b.GetComponentInChildren<TMP_Text>(true);text.text=label;text.fontSize=25;text.enableAutoSizing=false;At(b.transform,x,y,w,h);return b;}
    static void At(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
