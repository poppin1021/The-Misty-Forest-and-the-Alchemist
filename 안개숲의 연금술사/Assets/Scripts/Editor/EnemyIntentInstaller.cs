using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class EnemyIntentInstaller
{
    [MenuItem("Tools/안개숲/몬스터 행동 예고를 Canvas에 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();var data=new SerializedObject(battle);
        if(data.FindProperty("enemyIntentUI").objectReferenceValue==null)
        {
            var enemy=(RectTransform)data.FindProperty("enemyTarget").objectReferenceValue;
            var canvas=enemy.GetComponentInParent<Canvas>().rootCanvas;
            var text=(TMP_Text)data.FindProperty("enemyIntentText").objectReferenceValue;
            var font=text.font;
            var plate=Panel("EnemyIntentPanel",canvas.transform,new Color32(24,37,44,235));
            At(plate.rectTransform,480,335,610,118);
            var ui=plate.gameObject.AddComponent<EnemyIntentUI>();var fields=new SerializedObject(ui);
            var group=plate.gameObject.AddComponent<CanvasGroup>();Bind(fields,"visibility",group);
            var accent=Panel("IntentAccent",plate.transform,new Color32(244,155,130,255));At(accent.rectTransform,-301,0,5,118);Bind(fields,"accent",accent);
            var icon=Panel("ActionIcon",plate.transform,Color.white);icon.preserveAspect=true;At(icon.rectTransform,-258,7,58,58);Bind(fields,"actionIcon",icon);
            var name=Label("EnemyActionName",plate.transform,font,"다음 행동",24,new Color32(239,234,219,255));At(name.rectTransform,28,35,495,32);Bind(fields,"actionNameText",name);
            text.transform.SetParent(plate.transform,false);At(text.rectTransform,28,0,495,40);text.fontSize=30;text.alignment=TextAlignmentOptions.Center;
            var oldTrigger=text.GetComponent<EnemyTooltipTrigger>();if(oldTrigger!=null)UnityEngine.Object.DestroyImmediate(oldTrigger);text.raycastTarget=false;
            Bind(fields,"damageText",text);
            var summary=Label("EnemyDamageSummary",plate.transform,font,"예상 체력 피해",20,new Color32(220,217,210,255));At(summary.rectTransform,28,-37,535,30);Bind(fields,"summaryText",summary);
            var art=AssetDatabase.LoadAssetAtPath<ForestMapArt>("Assets/Art/UI/ForestMaps/ForestMapArt_Temp.asset");
            Bind(fields,"attackSprite",art.Icon(ForestNodeKind.Battle));Bind(fields,"preparationSprite",art.Icon(ForestNodeKind.Event));
            fields.ApplyModifiedPropertiesWithoutUndo();Bind(data,"enemyIntentUI",ui);data.ApplyModifiedPropertiesWithoutUndo();
            // 기존 행동 숫자의 툴팁 연결을 보존하고 패널 전체에서도 설명을 볼 수 있게 한다.
            var tooltip=(IngredientTooltipUI)data.FindProperty("ingredientTooltip").objectReferenceValue;
            var trigger=plate.gameObject.AddComponent<EnemyTooltipTrigger>();var hover=new SerializedObject(trigger);
            hover.FindProperty("kind").enumValueIndex=0;Bind(hover,"battle",battle);Bind(hover,"tooltip",tooltip);Bind(hover,"sourceText",text);hover.ApplyModifiedPropertiesWithoutUndo();
            plate.raycastTarget=true;
            var enemyName=(TMP_Text)data.FindProperty("enemyNameText").objectReferenceValue;
            enemyName.transform.SetParent(canvas.transform,false);
            At(enemyName.rectTransform,480,420,620,36);enemyName.fontSize=23;
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("PASS ENEMY INTENT INSTALL: editable EnemyIntentPanel and original tooltip connected");
    }
    static void Bind(SerializedObject o,string name,UnityEngine.Object value)=>o.FindProperty(name).objectReferenceValue=value;
    static Image Panel(string name,Transform parent,Color color){var o=new GameObject(name,typeof(RectTransform));o.layer=5;o.transform.SetParent(parent,false);var i=o.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;}
    static TMP_Text Label(string name,Transform parent,TMP_FontAsset font,string value,int size,Color color){var o=new GameObject(name,typeof(RectTransform));o.layer=5;o.transform.SetParent(parent,false);var t=o.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=color;t.raycastTarget=false;t.alignment=TextAlignmentOptions.Center;return t;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
