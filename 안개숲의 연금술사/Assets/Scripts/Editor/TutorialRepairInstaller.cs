using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 상점 원화·가격·전투 밸런스는 보존하고 안내 Canvas만 재배치한다.
public static class TutorialRepairInstaller
{
    static readonly Color Ink=new Color32(234,229,216,255);
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("Tools/안개숲/현재 UI에 맞게 튜토리얼 안내 복구")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Preparation.unity");var shop=UnityEngine.Object.FindAnyObjectByType<PreparationController>();var director=Ref<TutorialDirector>(shop,"tutorialDirector");var guide=Ref<TutorialGuideUI>(director,"guide");
        var canvas=guide.GetComponentInParent<Canvas>().rootCanvas;var panel=guide.transform.Find("GuidePanel")as RectTransform;At(panel,665,-45,410,440);
        Layout(guide,366,174,64,46,176,-96,90,95,-185,-95,-185,170,44);
        var secondary=canvas.transform.Find("ShopFreeTutorialGuide")?.GetComponent<TutorialGuideUI>();
        if(secondary==null){var go=UnityEngine.Object.Instantiate(guide.gameObject,canvas.transform,false);go.name="ShopFreeTutorialGuide";var copied=go.GetComponent<TutorialDirector>();if(copied!=null)UnityEngine.Object.DestroyImmediate(copied);secondary=go.GetComponent<TutorialGuideUI>();}
        panel=secondary.transform.Find("GuidePanel")as RectTransform;At(panel,0,-484,1760,112);
        Layout(secondary,1450,33,30,1,32,-31,28,768,-28,768,26,180,44,-120);
        Bind(director,"shopFreeGuide",secondary);Bind(director,"ordinaryGuide",null);
        ReplaceText(director,"shopPages",4,"description","상단에서 남은 코인을, 오른쪽 장바구니에서 담은 재료와 총 구매 금액을 확인하세요. 구매는 출발할 때 확정됩니다.");
        Hide(guide);Hide(secondary);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();director=Ref<TutorialDirector>(battle,"tutorialDirector");guide=Ref<TutorialGuideUI>(director,"guide");
        var end=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas.GetComponentsInChildren<Button>(true).Single(b=>b.name=="EndTurnButton");Bind(director,"endTurn",end.transform);
        ReplaceText(director,"battlePages",2,"description","재료 하나를 넣으면 만들 수 있는 물약 그림과 이름이 조합 안내창에 나타납니다. 물약에 마우스를 올리면 필요한 재료를 확인할 수 있어요.");
        Style(Ref<TMP_Text>(guide,"description"),22,18);Style(Ref<TMP_Text>(guide,"title"),25,20);Style(Ref<TMP_Text>(guide,"instruction"),19,17);
        Hide(guide);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS TUTORIAL REPAIR INSTALL: shop side guide + independent footer guide, live targets and turn button relinked, potion-image instructions, hidden editor overlays; shop art/prices untouched");
    }
    static void Layout(TutorialGuideUI g,float width,float titleY,float titleH,float descriptionY,float descriptionH,float instructionY,float instructionH,float nextX,float nextY,float skipX,float skipY,float buttonW,float buttonH,float textX=0)
    {
        var title=Ref<TMP_Text>(g,"title");At(title.rectTransform,textX,titleY,width,titleH);Style(title,24,20);
        var description=Ref<TMP_Text>(g,"description");At(description.rectTransform,textX,descriptionY,width,descriptionH);Style(description,22,19);
        var instruction=Ref<TMP_Text>(g,"instruction");At(instruction.rectTransform,textX,instructionY,width,instructionH);Style(instruction,20,17);instruction.color=new Color32(237,201,127,255);
        var next=Ref<Button>(g,"nextButton");At((RectTransform)next.transform,nextX,nextY,buttonW,buttonH);var skip=Ref<Button>(g,"skipButton");At((RectTransform)skip.transform,skipX,skipY,buttonW,buttonH);
        foreach(var b in new[]{next,skip}){b.targetGraphic.raycastTarget=true;foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))Style(t,20,18);}
        var panel=g.transform.Find("GuidePanel").GetComponent<Image>();panel.sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/MAINUI.png").OfType<Sprite>().Single();panel.type=Image.Type.Sliced;panel.color=Color.white;
    }
    static void Style(TMP_Text t,float max,float min){t.color=Ink;t.fontSize=max;t.enableAutoSizing=true;t.fontSizeMax=max;t.fontSizeMin=min;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false;}
    static void Hide(TutorialGuideUI g){var v=Ref<CanvasGroup>(g,"visibility");v.alpha=0;v.interactable=false;v.blocksRaycasts=false;Ref<RectTransform>(g,"focusFrame").gameObject.SetActive(false);}
    static void ReplaceText(TutorialDirector d,string array,int index,string field,string value){var s=new SerializedObject(d);s.FindProperty(array).GetArrayElementAtIndex(index).FindPropertyRelative(field).stringValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
