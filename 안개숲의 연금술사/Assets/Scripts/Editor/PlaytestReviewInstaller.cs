using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 기존 배치에서 필요한 파츠만 저장한다. 모든 크기/색/위치는 Canvas에서 편집 가능하다.
public static class PlaytestReviewInstaller
{
    static TMP_FontAsset font;
    static readonly Color Ink=new Color32(234,229,216,255),Blue=new Color32(56,104,161,255);
    static T Ref<T>(UnityEngine.Object o,string n) where T:UnityEngine.Object => (T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    [MenuItem("Tools/안개숲/플레이테스트 피드백 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var b=UnityEngine.Object.FindAnyObjectByType<BagController>();
        var result=UnityEngine.Object.FindAnyObjectByType<BattleResultController>();
        var backdrop=Ref<GameObject>(result,"resultPanel").GetComponent<Image>();
        Plain(backdrop,new Color(.015f,.018f,.025f,.22f));
        backdrop.raycastTarget=true;
        var window=Ref<RectTransform>(result,"resultWindow");Plain(window.GetComponent<Image>(),new Color(.018f,.022f,.03f,.64f));
        var outline=window.GetComponent<Outline>()??window.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.65f,.65f,.62f,.34f);outline.effectDistance=new Vector2(1,-1);
        EnemyArmor(b);ButtonsOnly();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");
        var owner=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();var site=Ref<GameObject>(owner,"siteRoot");
        var layout=site.GetComponent<CenteredChoiceLayout>()??site.AddComponent<CenteredChoiceLayout>();
        var data=new SerializedObject(owner);var buttons=data.FindProperty("actionButtons");layout.choices=new RectTransform[buttons.arraySize];
        for(int i=0;i<buttons.arraySize;i++)
        {var button=(Button)buttons.GetArrayElementAtIndex(i).objectReferenceValue;var r=(RectTransform)button.transform;At(r,0,-100,410,140);layout.choices[i]=r;}
        At(Ref<TMP_Text>(owner,"siteDescription").rectTransform,0,155,1300,150);
        At((RectTransform)Ref<Button>(owner,"continueButton").transform,0,-260,580,64);
        var relics=Ref<RelicRewardUI>(owner,"relicRewards");var relicLayout=relics.GetComponent<CenteredChoiceLayout>()??relics.gameObject.AddComponent<CenteredChoiceLayout>();
        relicLayout.choices=relics.cards.Select(c=>(RectTransform)c.root.transform).ToArray();relicLayout.gap=24;
        MaterialRewards(owner,site.transform);
        var tea=Ref<TeaBrewingUI>(owner,"teaUI");At((RectTransform)tea.closeButton.transform,0,-375,260,62);
        ButtonsOnly();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        foreach(string name in new[]{"Title","Prologue","Preparation"})
        {scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");ButtonsOnly();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
        // 기존 파일은 보관하고 사용 목록에서 버튼 외 효과음을 비운다.
        foreach(string guid in AssetDatabase.FindAssets("t:GameAudioLibrary"))
        {var lib=AssetDatabase.LoadAssetAtPath<GameAudioLibrary>(AssetDatabase.GUIDToAssetPath(guid));lib.cues=(lib.cues??new GameAudioLibrary.Cue[0]).Where(c=>c!=null&&c.sound==GameSfx.UiClick).ToArray();EditorUtility.SetDirty(lib);}
        AssetDatabase.SaveAssets();
        Debug.Log("PASS PLAYTEST REVIEW INSTALL: translucent result, enemy armor frame/icon/value, image material rewards, centered event choices and button-only sound in five scenes");
    }
    static void ButtonsOnly()
    {
        foreach(var audio in UnityEngine.Object.FindObjectsByType<GameAudioPlayer>(FindObjectsInactive.Include)){audio.buttonSoundsOnly=true;EditorUtility.SetDirty(audio);}
        foreach(var sound in UnityEngine.Object.FindObjectsByType<GameButtonSound>(FindObjectsInactive.Include)){sound.cue=GameSfx.UiClick;EditorUtility.SetDirty(sound);}
    }
    static void EnemyArmor(BagController b)
    {
        var bar=Ref<Slider>(b,"enemyHPBar");var root=(RectTransform)bar.transform;
        var frame=Child("EnemyArmorFrame",root);var im=frame.GetComponent<Image>()??frame.gameObject.AddComponent<Image>();
        Plain(im,Blue);Stretch(frame);frame.offsetMin=new Vector2(-6,-6);frame.offsetMax=new Vector2(6,6);frame.SetAsFirstSibling();
        Bind(b,"enemyArmorFrame",frame.gameObject);frame.gameObject.SetActive(false);
        var icon=Child("EnemyArmorIcon",root);var shield=icon.GetComponent<Image>()??icon.gameObject.AddComponent<Image>();
        Plain(shield,Color.white);shield.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/StatusIcons/Status_Armor.png");shield.preserveAspect=true;At(icon,-198,0,38,38);Bind(b,"enemyArmorIcon",shield);icon.gameObject.SetActive(false);
        var label=Text("EnemyArmorValue",root,"0",23);At(label.rectTransform,-239,0,48,40);label.color=new Color32(145,187,238,255);Bind(b,"enemyArmorValue",label);label.gameObject.SetActive(false);
    }
    static void MaterialRewards(ForestExplorationUI owner,Transform parent)
    {
        var root=Child("MaterialRewardChoices",parent);Stretch(root);
        var ui=root.GetComponent<MaterialRewardUI>()??root.gameObject.AddComponent<MaterialRewardUI>();ui.owner=owner;
        ui.ingredients=UnityEngine.Object.FindAnyObjectByType<MapMerchantUI>(FindObjectsInactive.Include).ingredients;
        var tip=UnityEngine.Object.FindAnyObjectByType<IngredientTooltipUI>(FindObjectsInactive.Include);
        ui.cards=new MaterialRewardUI.Card[3];
        for(int i=0;i<3;i++)
        {
            var card=Child("MaterialRewardCard"+i,root);At(card,(i-1)*434,-55,410,280);
            var bg=card.GetComponent<Image>()??card.gameObject.AddComponent<Image>();Plain(bg,new Color32(45,46,48,240));bg.raycastTarget=true;
            var button=card.GetComponent<Button>()??card.gameObject.AddComponent<Button>();button.targetGraphic=bg;
            if(card.GetComponent<GameButtonSound>()==null)card.gameObject.AddComponent<GameButtonSound>();
            var icon=Child("IngredientIcon",card);var image=icon.GetComponent<Image>()??icon.gameObject.AddComponent<Image>();Plain(image,Color.white);image.preserveAspect=true;At(icon,0,53,112,112);
            var name=Text("IngredientName",card,"재료",27);At(name.rectTransform,0,-36,370,58);
            var quantity=Text("Quantity",card,"선택하여 받기",22);At(quantity.rectTransform,0,-104,370,52);
            var hint=card.GetComponent<UIHoverHint>()??card.gameObject.AddComponent<UIHoverHint>();hint.tooltip=tip;hint.category="재료 보상";
            ui.cards[i]=new MaterialRewardUI.Card{root=card.gameObject,icon=image,nameText=name,quantity=quantity,button=button,hint=hint};
        }
        var layout=root.GetComponent<CenteredChoiceLayout>()??root.gameObject.AddComponent<CenteredChoiceLayout>();layout.choices=ui.cards.Select(c=>(RectTransform)c.root.transform).ToArray();layout.gap=24;
        Bind(owner,"materialRewards",ui);root.gameObject.SetActive(false);EditorUtility.SetDirty(ui);
    }
    static void Plain(Image i,Color c){i.sprite=null;i.type=Image.Type.Simple;i.color=c;i.raycastTarget=false;}
    static RectTransform Child(string name,Transform parent)
    {var old=parent.Find(name)as RectTransform;if(old!=null)return old;var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return(RectTransform)go.transform;}
    static TMP_Text Text(string name,Transform parent,string value,float size)
    {var r=Child(name,parent);var t=r.GetComponent<TMP_Text>()??r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=Ink;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
}
