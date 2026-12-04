using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 새 그림의 위치와 클릭 영역을 씬/프리팹에 저장한다.
public static class ShopBagReadoutFixInstaller
{
    static Sprite Part(string atlas,int i)=>AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/"+atlas+".png").OfType<Sprite>().Single(s=>s.name==atlas+"_"+i);
    static T Ref<T>(UnityEngine.Object o,string field)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(field).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string field,UnityEngine.Object value){var d=new SerializedObject(o);d.FindProperty(field).objectReferenceValue=value;d.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("Tools/안개숲/상점 깃발·가방 버튼·몬스터 예고 위치 수정")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        ApplyCardPrefab();var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");ApplyBattle();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);SceneView.RepaintAll();
        Debug.Log("PASS SHOP BAG READOUT FIX: harvest/shortage flag prefab, bag raycast/button/event restored, compact readout lowered above each monster");
    }
    public static void ApplyCardPrefab()
    {
        const string path="Assets/Prefabs/IngredientSelectionCard.prefab";var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var card=root.GetComponent<IngredientSelectionCardUI>();var r=Child("MarketFlag",root.transform);At(r,-130,78,98,58);
            var image=r.GetComponent<Image>()??r.gameObject.AddComponent<Image>();image.sprite=Part("START SHOP",15);image.color=Color.white;image.preserveAspect=true;image.raycastTarget=false;
            var lr=Child("Label",r);At(lr,0,-2,88,36);lr.localRotation=Quaternion.Euler(0,0,10);
            var label=lr.GetComponent<TMP_Text>()??lr.gameObject.AddComponent<TextMeshProUGUI>();label.font=Ref<TMP_Text>(card,"ingredientNameText").font;label.fontSize=19;label.fontStyle=FontStyles.Bold;label.alignment=TextAlignmentOptions.Center;label.color=Color.white;label.raycastTarget=false;label.text="풍년";
            Bind(card,"marketFlag",image);Bind(card,"marketFlagLabel",label);Bind(card,"harvestFlag",Part("START SHOP",15));Bind(card,"shortageFlag",Part("START SHOP",16));
            At(Ref<Image>(card,"ingredientIcon").rectTransform,-118,-4,100,102);
            r.gameObject.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    public static void ApplyBattle()
    {
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
        var buttons=canvas.GetComponentsInChildren<Button>(true);var bag=buttons.Single(b=>b.name=="BagButton");var end=buttons.Single(b=>b.name=="EndTurnButton");
        var im=bag.GetComponent<Image>();var sample=end.targetGraphic as Image;im.sprite=sample.sprite;im.overrideSprite=null;im.type=sample.type;im.color=Color.white;im.preserveAspect=false;im.raycastTarget=true;bag.targetGraphic=im;bag.transition=end.transition;bag.colors=end.colors;
        var rect=(RectTransform)bag.transform;rect.sizeDelta=((RectTransform)end.transform).sizeDelta;rect.anchoredPosition=new Vector2(((RectTransform)end.transform).anchoredPosition.x,18);
        foreach(var label in bag.GetComponentsInChildren<TMP_Text>(true)){label.gameObject.SetActive(true);label.text="가방";At(label.rectTransform,0,0,138,48);label.fontSize=24;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;}
        var icon=bag.transform.Find("MenuIcon");if(icon!=null)icon.gameObject.SetActive(false);
        if(Enumerable.Range(0,bag.onClick.GetPersistentEventCount()).All(i=>bag.onClick.GetPersistentMethodName(i)!=nameof(BagController.ToggleBagPanel)))UnityEventTools.AddPersistentListener(bag.onClick,battle.ToggleBagPanel);
        var anchor=canvas.GetComponentInChildren<EnemyReadoutAnchorUI>(true);anchor.aboveHeadOffset=new Vector2(0,12);anchor.Refresh();
        var name=Ref<TMP_Text>(battle,"enemyNameText");name.rectTransform.anchoredPosition=new Vector2(0,68);name.rectTransform.sizeDelta=new Vector2(620,30);
        var intent=canvas.GetComponentInChildren<EnemyIntentUI>(true);((RectTransform)intent.transform).anchoredPosition=new Vector2(0,28);
        var action=Ref<Image>(intent,"actionIcon");At(action.rectTransform,0,2,32,32);
        var damage=Ref<TMP_Text>(intent,"damageText");At(damage.rectTransform,0,-28,110,24);damage.fontSize=24;damage.fontSizeMax=24;damage.fontSizeMin=22;
        var badge=Ref<Image>(intent,"combinedEffectMark");if(badge!=null)At(badge.rectTransform,7,-7,18,18);
        EditorUtility.SetDirty(anchor);EditorUtility.SetDirty(bag);
    }
    static RectTransform Child(string name,Transform parent){var old=parent.Find(name)as RectTransform;if(old!=null)return old;var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return(RectTransform)go.transform;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
