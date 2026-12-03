using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class AgreedCombatInstaller
{
    static TMP_FontAsset font;static ForestMapArt map;static SerializedObject battleData;static BagController battle;static IngredientTooltipUI tooltip;
    [MenuItem("Tools/안개숲/확정 패턴과 아이콘 UI 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        battle=UnityEngine.Object.FindAnyObjectByType<BagController>();battleData=new SerializedObject(battle);
        font=((TMP_Text)battleData.FindProperty("enemyIntentText").objectReferenceValue).font;
        tooltip=(IngredientTooltipUI)battleData.FindProperty("ingredientTooltip").objectReferenceValue;
        map=AssetDatabase.LoadAssetAtPath<ForestMapArt>("Assets/Art/UI/ForestMaps/ForestMapArt_Temp.asset");
        var canvas=((RectTransform)battleData.FindProperty("enemyTarget").objectReferenceValue).GetComponentInParent<Canvas>().rootCanvas;
        BuildIntent();
        if(battleData.FindProperty("combatStatusUI").objectReferenceValue==null)BuildStatus(canvas.transform);
        var old=(TMP_Text)battleData.FindProperty("enemyDebuffText").objectReferenceValue;old.gameObject.SetActive(false);
        BuildTokenMarker();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("PASS AGREED COMBAT INSTALL: icon-only intent, editable status icons and prefab contamination mark");
    }
    static Sprite FieldSprite(string name)=>(Sprite)battleData.FindProperty(name).objectReferenceValue;
    static void BuildIntent()
    {
        var ui=(EnemyIntentUI)battleData.FindProperty("enemyIntentUI").objectReferenceValue;var fields=new SerializedObject(ui);var root=(RectTransform)ui.transform;
        At(root,480,355,270,92);root.GetComponent<Image>().color=new Color(.03f,.07f,.09f,.5f);
        foreach(string name in new[]{"EnemyActionName","EnemyDamageSummary"}){var old=root.Find(name);if(old!=null)old.gameObject.SetActive(false);}
        var primary=root.Find("PrimaryIntent") as RectTransform;
        if(primary==null)primary=Rect("PrimaryIntent",root);At(primary,0,0,110,84);
        var icon=(Image)fields.FindProperty("actionIcon").objectReferenceValue;icon.transform.SetParent(primary,false);At(icon.rectTransform,0,15,42,42);
        var number=(TMP_Text)fields.FindProperty("damageText").objectReferenceValue;number.transform.SetParent(primary,false);At(number.rectTransform,0,-25,110,32);number.enableAutoSizing=true;number.fontSizeMin=18;number.fontSizeMax=28;
        var secondary=root.Find("SecondaryIntent") as RectTransform;
        if(secondary==null)secondary=Rect("SecondaryIntent",root);At(secondary,0,0,110,84);
        var second=secondary.GetComponentInChildren<Image>(true)??Image("EffectIcon",secondary,Color.white);second.preserveAspect=true;At(second.rectTransform,0,15,42,42);
        var value=secondary.GetComponentInChildren<TMP_Text>(true)??Text("EffectValue",secondary,"1",26);At(value.rectTransform,0,-25,110,32);
        var group=root.GetComponent<HorizontalLayoutGroup>()??root.gameObject.AddComponent<HorizontalLayoutGroup>();group.childControlWidth=group.childControlHeight=false;group.childForceExpandHeight=group.childForceExpandWidth=false;group.childAlignment=TextAnchor.MiddleCenter;group.spacing=10;
        var accent=(Image)fields.FindProperty("accent").objectReferenceValue;accent.gameObject.SetActive(false);
        Bind(fields,"effectIcon",second);Bind(fields,"effectValue",value);Bind(fields,"secondaryRoot",secondary.gameObject);
        Bind(fields,"attackSprite",map.Icon(ForestNodeKind.Battle));Bind(fields,"preparationSprite",map.unknownIcon);
        Bind(fields,"shieldSprite",FieldSprite("armorLeafSprite"));Bind(fields,"weakSprite",FieldSprite("sleepPowderSprite"));
        Bind(fields,"strengthSprite",map.Icon(ForestNodeKind.Battle));Bind(fields,"bleedSprite",FieldSprite("redPotionSprite"));Bind(fields,"corruptionSprite",map.Icon(ForestNodeKind.Event));
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
    static void BuildStatus(Transform canvas)
    {
        var root=Rect("CombatStatusIcons",canvas);Stretch(root);
        var controller=root.gameObject.AddComponent<CombatStatusUI>();var data=new SerializedObject(controller);var slots=data.FindProperty("slots");slots.arraySize=12;
        var enemy=Rect("EnemyEffects",root);At(enemy,205,80,76,440);var vertical=enemy.gameObject.AddComponent<VerticalLayoutGroup>();vertical.childControlHeight=vertical.childControlWidth=false;vertical.childForceExpandHeight=vertical.childForceExpandWidth=false;vertical.spacing=4;vertical.childAlignment=TextAnchor.UpperCenter;
        var player=Rect("PlayerEffects",root);At(player,-480,-200,360,52);var horizontal=player.gameObject.AddComponent<HorizontalLayoutGroup>();horizontal.childControlHeight=horizontal.childControlWidth=false;horizontal.childForceExpandHeight=horizontal.childForceExpandWidth=false;horizontal.spacing=6;horizontal.childAlignment=TextAnchor.MiddleCenter;
        CombatMark[] enemyKeys={CombatMark.Armor,CombatMark.Strength,CombatMark.NextAttack,CombatMark.Weak,CombatMark.Poison,CombatMark.Burn,CombatMark.Vulnerable,CombatMark.PhaseTwo};
        CombatMark[] playerKeys={CombatMark.Weak,CombatMark.Bleed,CombatMark.Corruption,CombatMark.Afterheat};int index=0;
        foreach(var key in enemyKeys)BuildSlot(slots.GetArrayElementAtIndex(index++),enemy,false,key);
        foreach(var key in playerKeys)BuildSlot(slots.GetArrayElementAtIndex(index++),player,true,key);
        data.ApplyModifiedPropertiesWithoutUndo();Bind(battleData,"combatStatusUI",controller);battleData.ApplyModifiedPropertiesWithoutUndo();
    }
    static void BuildSlot(SerializedProperty slot,Transform parent,bool player,CombatMark key)
    {
        var panel=Image(key.ToString(),parent,new Color32(24,36,41,225));At(panel.rectTransform,0,0,72,44);panel.raycastTarget=true;
        var icon=Image("Icon",panel.transform,Color.white);icon.preserveAspect=true;icon.sprite=Icon(key);At(icon.rectTransform,-16,0,31,31);
        var value=Text("Value",panel.transform,"1",19);At(value.rectTransform,19,0,38,35);
        var hover=panel.gameObject.AddComponent<CombatStatusTooltip>();var fields=new SerializedObject(hover);Bind(fields,"battle",battle);Bind(fields,"tooltip",tooltip);fields.FindProperty("player").boolValue=player;fields.FindProperty("key").enumValueIndex=(int)key;fields.ApplyModifiedPropertiesWithoutUndo();
        slot.FindPropertyRelative("player").boolValue=player;slot.FindPropertyRelative("key").enumValueIndex=(int)key;slot.FindPropertyRelative("root").objectReferenceValue=panel.gameObject;slot.FindPropertyRelative("value").objectReferenceValue=value;
        panel.gameObject.SetActive(false);
    }
    static Sprite Icon(CombatMark key)
    {
        var dedicated=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/StatusIcons/Status_"+key+".png");if(dedicated!=null)return dedicated;
        switch(key)
        {
            case CombatMark.Armor:return FieldSprite("armorLeafSprite");
            case CombatMark.Strength:return map.Icon(ForestNodeKind.Battle);
            case CombatMark.NextAttack:return FieldSprite("redBerrySprite");
            case CombatMark.Weak:return FieldSprite("sleepPowderSprite");
            case CombatMark.Poison:return FieldSprite("tealPotionSprite");
            case CombatMark.Burn:return FieldSprite("emberScaleSprite");
            case CombatMark.Vulnerable:return FieldSprite("rottenStarThornSprite");
            case CombatMark.Bleed:return FieldSprite("redPotionSprite");
            case CombatMark.Corruption:return map.Icon(ForestNodeKind.Event);
            case CombatMark.PhaseTwo:return map.Icon(ForestNodeKind.Elite);
            default:return FieldSprite("yellowPotionSprite");
        }
    }
    static void BuildTokenMarker()
    {
        const string path="Assets/Prefabs/TokenButton.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
        try
        {
            if(prefab.transform.Find("ContaminationMark")==null)
            {
                var cover=Image("ContaminationMark",prefab.transform,new Color(.18f,.02f,.24f,.65f));Stretch(cover.rectTransform);
                var icon=Image("LockedIcon",cover.transform,Color.white);icon.sprite=map.Icon(ForestNodeKind.Event);icon.preserveAspect=true;At(icon.rectTransform,0,0,48,48);
                cover.gameObject.SetActive(false);PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
    }
    static void Bind(SerializedObject o,string field,UnityEngine.Object value)=>o.FindProperty(field).objectReferenceValue=value;
    static RectTransform Rect(string name,Transform parent){var o=new GameObject(name,typeof(RectTransform));o.layer=5;o.transform.SetParent(parent,false);return o.GetComponent<RectTransform>();}
    static Image Image(string name,Transform parent,Color color){var r=Rect(name,parent);var i=r.gameObject.AddComponent<UnityEngine.UI.Image>();i.color=color;i.raycastTarget=false;return i;}
    static TMP_Text Text(string name,Transform parent,string text,int size){var r=Rect(name,parent);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=new Color32(239,234,219,255);t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
}
