using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CatalystInstaller
{
    static T F<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>new SerializedObject(o).FindProperty(n).objectReferenceValue as T;
    static void Link(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static TMP_FontAsset font;static Image frame;static IngredientTooltipUI tooltip;
    static void At(Transform t,float x,float y,float w,float h){var r=(RectTransform)t;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static GameObject Root(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return go;}
    static Image Image(string name,Transform parent,Sprite sprite){var go=Root(name,parent);var im=go.AddComponent<Image>();im.sprite=sprite;im.raycastTarget=false;im.preserveAspect=true;return im;}
    static Image Panel(string name,Transform parent){var im=Image(name,parent,frame.sprite);im.type=frame.type;im.preserveAspect=false;im.pixelsPerUnitMultiplier=frame.pixelsPerUnitMultiplier;im.color=frame.color;im.raycastTarget=true;return im;}
    static TMP_Text Text(string name,Transform parent,string value,int size,float x,float y,float w,float h){var go=Root(name,parent);var t=go.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=new Color32(235,225,203,255);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;At(t.transform,x,y,w,h);return t;}
    static Button Button(string name,Transform parent,float x,float y,float w,float h){var image=Panel(name,parent);At(image.transform,x,y,w,h);var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.navigation=new Navigation{mode=Navigation.Mode.None};image.gameObject.AddComponent<GameButtonSound>();return b;}
    static UIHoverHint Hint(Button b,CatalystDefinition d){var h=b.GetComponent<UIHoverHint>()??b.gameObject.AddComponent<UIHoverHint>();h.tooltip=tooltip;h.title=d.name;h.category="촉매제 · 대기 "+d.cooldown+"턴";h.description=d.description;return h;}
    static Sprite Status(CombatStatusUI ui,CombatMark key)
    {
        var so=new SerializedObject(ui);var a=so.FindProperty("slots");
        for(int i=0;i<a.arraySize;i++){var row=a.GetArrayElementAtIndex(i);if(row.FindPropertyRelative("key").enumValueIndex!=(int)key)continue;var go=(GameObject)row.FindPropertyRelative("root").objectReferenceValue;var icon=go.transform.Find("Icon");if(icon!=null)return icon.GetComponent<Image>().sprite;}
        return null;
    }
    [MenuItem("Tools/안개숲/촉매제 스킬과 장착 창 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");var b=UnityEngine.Object.FindAnyObjectByType<BagController>();
        var canvas=b.GetComponentInParent<Canvas>();if(canvas==null)canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c=>c.isRootCanvas);
        font=F<TMP_Text>(b,"playerStatusText").font;frame=F<Button>(b,"craftButton").image;tooltip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);
        const string path="Assets/Prefabs/CatalystVisuals.asset";var art=AssetDatabase.LoadAssetAtPath<CatalystVisuals>(path);
        if(art==null){art=ScriptableObject.CreateInstance<CatalystVisuals>();AssetDatabase.CreateAsset(art,path);}
        var status=canvas.GetComponentInChildren<CombatStatusUI>(true);art.heat=Status(status,CombatMark.Afterheat);art.amplify=Status(status,CombatMark.Vulnerable);
        var hud=canvas.GetComponentInChildren<BattleHudUI>(true);art.draw=F<Button>(hud,"pouchButton").transform.Find("MenuIcon").GetComponent<Image>().sprite;art.guard=F<Image>(b,"enemyArmorIcon").sprite;
        if(CatalystCatalog.All.Any(d=>art.Get(d.id)==null))throw new Exception("촉매제 임시 아이콘 연결을 확인해주세요.");EditorUtility.SetDirty(art);
        var ui=canvas.GetComponentInChildren<CatalystBattleUI>(true);
        if(ui==null){
            var footer=canvas.transform.Find("CraftingMatImage");var reserved=footer.Find("ReservedSkills");if(reserved!=null)reserved.gameObject.SetActive(false);
            var root=Root("CatalystSkills",footer);At(root.transform,-128,-8,320,112);ui=root.AddComponent<CatalystBattleUI>();ui.battle=b;ui.visuals=art;ui.slots=new CatalystBattleUI.Slot[2];
            for(int i=0;i<2;i++){
                var button=Button(i==0?"LeftCatalyst":"RightCatalyst",root.transform,i==0?-132:132,0,64,100);
                var icon=Image("Icon",button.transform,null);At(icon.transform,0,3,40,40);
                var name=Text("Name",button.transform,"촉매제",16,0,35,62,24);var stateText=Text("Cooldown",button.transform,"없음",16,0,-35,62,24);
                ui.slots[i]=new CatalystBattleUI.Slot{button=button,icon=icon,nameText=name,stateText=stateText,hint=Hint(button,CatalystCatalog.All[i])};
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");var e=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c=>c.isRootCanvas);
        tooltip=canvas.GetComponentInChildren<IngredientTooltipUI>(true);frame=F<Button>(e,"continueButton").image;font=F<TMP_Text>(e,"siteTitle").font;
        var merchant=canvas.GetComponentInChildren<MapMerchantUI>(true);merchant.catalystVisuals=art;var rewards=canvas.GetComponentInChildren<MaterialRewardUI>(true);rewards.catalystVisuals=art;
        var loadout=canvas.GetComponentInChildren<CatalystLoadoutUI>(true);
        if(loadout==null){
            var root=Root("CatalystLoadoutController",canvas.transform);loadout=root.AddComponent<CatalystLoadoutUI>();loadout.visuals=art;
            loadout.openButton=Button("OpenCatalysts",root.transform,-750,422,220,56);Text("Label",loadout.openButton.transform,"촉매제",24,0,0,200,50);
            var panel=Root("CatalystLoadoutPanel",root.transform);var pr=(RectTransform)panel.transform;pr.anchorMin=Vector2.zero;pr.anchorMax=Vector2.one;pr.offsetMin=pr.offsetMax=Vector2.zero;
            // The controller fills the Canvas; its overlay blocks all underlying controls.
            var rr=(RectTransform)root.transform;rr.anchorMin=Vector2.zero;rr.anchorMax=Vector2.one;rr.offsetMin=rr.offsetMax=Vector2.zero;
            var dim=panel.AddComponent<Image>();dim.color=new Color(0,0,0,.65f);dim.raycastTarget=true;
            var oldFrame=frame;frame=F<TMP_Text>(e,"siteTitle").transform.parent.GetComponent<Image>()??frame;
            var window=Panel("CatalystWindow",panel.transform);At(window.transform,0,0,1100,620);frame=oldFrame;
            Text("Title",window.transform,"촉매제",36,0,260,1000,56);loadout.count=Text("EquippedCount",window.transform,"장착 0 / 2",24,0,202,1000,40);
            loadout.closeButton=Button("Close",window.transform,0,-260,260,56);Text("Label",loadout.closeButton.transform,"닫기",24,0,0,240,50);
            loadout.cards=new CatalystLoadoutUI.Card[4];
            for(int i=0;i<4;i++){
                var d=CatalystCatalog.All[i];var button=Button(d.id,window.transform,i%2==0?-245:245,i<2?80:-110,460,170);
                var icon=Image("Icon",button.transform,art.Get(d.id));At(icon.transform,-180,8,62,62);
                var name=Text("Name",button.transform,d.name,25,30,52,330,36);var desc=Text("Description",button.transform,d.description,23,30,0,330,50);var state=Text("State",button.transform,"미보유",21,30,-56,330,32);
                loadout.cards[i]=new CatalystLoadoutUI.Card{id=d.id,button=button,icon=icon,nameText=name,description=desc,state=state,hint=Hint(button,d)};
            }
            loadout.panel=panel;panel.SetActive(false);
        }
        Link(e,"catalystsUI",loadout);EditorUtility.SetDirty(merchant);EditorUtility.SetDirty(rewards);EditorUtility.SetDirty(loadout);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("PASS CATALYST INSTALL: two editable battle slots, four owned/equip cards, merchant and reward icons linked; user UI images retained");
    }
}
