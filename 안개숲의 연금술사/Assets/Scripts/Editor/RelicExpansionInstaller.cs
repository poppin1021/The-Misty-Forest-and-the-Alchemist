using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RelicExpansionInstaller
{
    const string LibraryPath="Assets/Art/Relics/RelicVisualLibrary.asset";
    [MenuItem("Tools/안개숲/유물 20종과 보유 목록 페이지 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;UpdateArtwork();
        foreach(string name in new[]{"BattleTest","Exploration"}){
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            foreach(var ui in UnityEngine.Object.FindObjectsByType<RelicCollectionUI>(FindObjectsInactive.Include))UpdateCollection(ui);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS RELIC EXPANSION INSTALL: 20 art mappings, existing ten sprites preserved, editable pagination and overflow count in both scenes");
    }
    public static void UpdateArtwork()
    {
        var library=AssetDatabase.LoadAssetAtPath<RelicVisualLibrary>(LibraryPath);if(library==null)throw new Exception("유물 이미지 목록을 확인해주세요.");
        var old=library.entries??new RelicVisualLibrary.Entry[0];
        string[] temporary={"Status_Attack","Status_Poison","Status_Afterheat","Status_Burn","Status_Weak","Status_Vulnerable","Status_Bleed","Status_AttackWeak","Status_Corruption","Status_Preparation"};
        library.entries=RelicCatalog.All.Select((r,i)=>{
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Relics/NewRelics/"+r.id+".png");
            if(sprite==null)sprite=Array.Find(old,e=>e.id==r.id&&e.sprite!=null)?.sprite;
            if(sprite==null&&i<10)sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/RELICS.png").OfType<Sprite>().First(s=>s.name=="RELICS_"+i);
            if(sprite==null)sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/StatusIcons/"+temporary[i-10]+".png");
            if(sprite==null)throw new Exception("유물 임시 아이콘 연결 실패: "+r.id);
            return new RelicVisualLibrary.Entry{id=r.id,sprite=sprite};
        }).ToArray();EditorUtility.SetDirty(library);
    }
    public static void UpdateCollection(RelicCollectionUI ui)
    {
        var window=ui.closeButton.transform.parent;
        ui.previousPageButton=PageButton(ui,"RelicPreviousPage","이전",-220);
        ui.nextPageButton=PageButton(ui,"RelicNextPage","다음",220);
        var existing=window.Find("RelicPageText");
        if(existing==null){var go=UnityEngine.Object.Instantiate(ui.closeButton.GetComponentInChildren<TMP_Text>(true).gameObject,window,false);go.name="RelicPageText";existing=go.transform;}
        ui.pageText=existing.GetComponent<TMP_Text>();ui.pageText.text="1 / 2";ui.pageText.fontSize=22;ui.pageText.raycastTarget=false;At(ui.pageText.rectTransform,0,-285,180,48);
        var strip=ui.stripIcons[0].transform.parent;existing=strip.Find("RelicOverflowText");
        if(existing==null){var go=UnityEngine.Object.Instantiate(ui.stripLabel.gameObject,strip,false);go.name="RelicOverflowText";existing=go.transform;}
        ui.overflowText=existing.GetComponent<TMP_Text>();ui.overflowText.text="";ui.overflowText.fontSize=18;ui.overflowText.raycastTarget=false;
        var last=ui.stripIcons.Last().rectTransform;var rr=ui.overflowText.rectTransform;rr.anchorMin=last.anchorMin;rr.anchorMax=last.anchorMax;rr.pivot=last.pivot;rr.anchoredPosition=last.anchoredPosition+new Vector2(42,0);rr.sizeDelta=new Vector2(60,30);rr.localScale=Vector3.one;existing.gameObject.SetActive(false);
        EditorUtility.SetDirty(ui);
    }
    static Button PageButton(RelicCollectionUI ui,string name,string label,float x)
    {
        var window=ui.closeButton.transform.parent;var child=window.Find(name);
        if(child==null){var go=UnityEngine.Object.Instantiate(ui.closeButton.gameObject,window,false);go.name=name;child=go.transform;}
        var b=child.GetComponent<Button>();b.onClick=new Button.ButtonClickedEvent();var t=b.GetComponentInChildren<TMP_Text>(true);t.text=label;t.fontSize=22;At((RectTransform)child,x,-285,170,48);return b;
    }
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
