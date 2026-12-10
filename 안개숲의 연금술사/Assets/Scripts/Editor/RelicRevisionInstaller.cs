using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RelicRevisionInstaller
{
    [MenuItem("Tools/안개숲/재료 선택 창을 Canvas에 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();var canvas=battle.GetComponentInChildren<Canvas>();
        if(canvas==null)canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
        var collection=UnityEngine.Object.FindAnyObjectByType<RelicCollectionUI>();
        var font=collection.closeButton.GetComponentInChildren<TMP_Text>(true).font;
        var ui=TokenChoiceUI.Create(canvas.transform,font);
        var window=ui.transform.Find("ChoiceWindow").GetComponent<Image>();var source=collection.closeButton.transform.parent.GetComponent<Image>();
        if(source!=null){window.sprite=source.sprite;window.type=source.type;window.color=source.color;}
        var card=collection.slots[0].root.GetComponent<Image>();
        var getSprite=typeof(BagController).GetMethod("GetTokenSprite",BindingFlags.Instance|BindingFlags.NonPublic);
        foreach(var slot in ui.slots){
            if(card!=null){var image=slot.button.GetComponent<Image>();image.sprite=card.sprite;image.type=card.type;image.color=card.color;}
            slot.icon.sprite=(Sprite)getSprite.Invoke(battle,new object[]{slot.ingredient});slot.amountText.text="남은 수량 1개";
            slot.nameText.color=new Color(.9f,.87f,.8f,1);slot.amountText.color=slot.nameText.color;
        }
        ui.gameObject.SetActive(false);EditorUtility.SetDirty(ui);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS RELIC REVISION INSTALL: nine editable ingredient choices stored in BattleTest Canvas");
    }
}
