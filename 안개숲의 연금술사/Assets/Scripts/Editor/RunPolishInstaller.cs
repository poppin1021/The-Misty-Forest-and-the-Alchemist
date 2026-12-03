using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 편집 시 한 번 실행한다. 창과 아이콘은 씬/프리팹/이미지 목록에 저장해 Inspector에서 수정한다.
public static class RunPolishInstaller
{
    const string LibraryPath="Assets/Art/Relics/RelicVisualLibrary.asset";
    static TMP_FontAsset font;
    static readonly Color Ink=new Color32(239,234,219,255),Gold=new Color32(214,189,138,255),Slate=new Color32(37,53,56,255);
    static Sprite[] ingredients;
    static RelicVisualLibrary library;
    [MenuItem("Tools/안개숲/유물 차 전투속도 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        if(font==null)throw new Exception("한글 글꼴 연결을 확인해주세요.");
        BuildLibrary();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();
        var spriteMethod=typeof(BagController).GetMethod("GetTokenSprite",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
        ingredients=IngredientCatalog.AllIngredients.Select(name=>(Sprite)spriteMethod.Invoke(battle,new object[]{name})).ToArray();
        var canvas=battle.GetComponentsInParent<Canvas>().FirstOrDefault();
        if(canvas==null)canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
        if(canvas.GetComponent<RunProgressTracker>()==null)canvas.gameObject.AddComponent<RunProgressTracker>();
        Collection(canvas.transform,battle);
        BattleSpeed(canvas.transform);
        NormalizeText(canvas.transform);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");
        var owner=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();
        var serial=new SerializedObject(owner);canvas=owner.GetComponentInParent<Canvas>()?.rootCanvas??UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
        if(canvas.GetComponent<RunProgressTracker>()==null)canvas.gameObject.AddComponent<RunProgressTracker>();
        Collection(canvas.transform,null);
        if(serial.FindProperty("relicRewards").objectReferenceValue==null)BuildReward(owner,serial);
        if(serial.FindProperty("teaUI").objectReferenceValue==null)BuildTea(owner,serial,canvas.transform);
        if(serial.FindProperty("runSummaryText").objectReferenceValue==null)
        {
            var site=(GameObject)serial.FindProperty("siteRoot").objectReferenceValue;
            var text=Text("RunSummaryText",site.transform,"탐험 결과",25,Ink);At(text.rectTransform,0,-12,1340,390);
            text.textWrappingMode=TextWrappingModes.Normal;text.gameObject.SetActive(false);Bind(owner,"runSummaryText",text);
        }
        NormalizeText(canvas.transform);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        TitleSpeed();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();Debug.Log("PASS RUN POLISH INSTALL: ten relic sprites/library, owned relic panels in two scenes, three relic reward cards, nine tea choices, pacing controls in title/pause, run summary wired in editable Canvas");
    }
    static void BuildLibrary()
    {
        AssetDatabase.Refresh();
        library=AssetDatabase.LoadAssetAtPath<RelicVisualLibrary>(LibraryPath);
        if(library==null){library=ScriptableObject.CreateInstance<RelicVisualLibrary>();AssetDatabase.CreateAsset(library,LibraryPath);}
        library.entries=new RelicVisualLibrary.Entry[RelicCatalog.All.Length];
        for(int i=0;i<RelicCatalog.All.Length;i++)
        {
            string id=RelicCatalog.All[i].id;string path="Assets/Art/Relics/Relic_"+id+".png";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);if(imp==null)throw new Exception("유물 이미지 없음: "+path);
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;
            imp.filterMode=FilterMode.Bilinear;imp.maxTextureSize=256;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
            library.entries[i]=new RelicVisualLibrary.Entry{id=id,sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path)};
            if(library.entries[i].sprite==null)throw new Exception("유물 Sprite 연결 실패: "+id);
        }
        EditorUtility.SetDirty(library);
    }
    static void NormalizeText(Transform canvas)
    {
        foreach(var text in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if(text.GetComponentInParent<RelicRewardUI>(true)==null&&text.GetComponentInParent<RelicCollectionUI>(true)==null&&text.GetComponentInParent<TeaBrewingUI>(true)==null)continue;
            text.textWrappingMode=TextWrappingModes.Normal;text.enableAutoSizing=true;text.fontSizeMax=text.fontSize;text.fontSizeMin=Mathf.Max(15,text.fontSize*.75f);
        }
        foreach(var ui in canvas.GetComponentsInChildren<RelicCollectionUI>(true))foreach(var slot in ui.slots)
        {
            var r=slot.root.transform as RectTransform;r.sizeDelta=new Vector2(r.sizeDelta.x,245);
            At(slot.icon.rectTransform,0,65,86,86);At(slot.description.rectTransform,0,-76,248,90);At(slot.nameText.rectTransform,0,-2,250,44);
        }
    }
    static void Collection(Transform canvas,BagController battle)
    {
        if(canvas.GetComponentInChildren<RelicCollectionUI>(true)!=null)return;
        var root=Rect("RelicCollection",canvas);Stretch(root);var ui=root.gameObject.AddComponent<RelicCollectionUI>();ui.library=library;ui.battle=battle;
        RectTransform strip;
        if(battle!=null)
        {
            var old=canvas.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="RelicStatus");
            if(old==null)throw new Exception("기존 유물 표시 영역이 없습니다.");
            strip=(RectTransform)old.transform.parent;old.gameObject.SetActive(false);
        }
        else
        {
            strip=Panel("OwnedRelicStrip",root,new Color32(24,39,41,255)).rectTransform;
            strip.anchorMin=strip.anchorMax=new Vector2(0,1);strip.pivot=new Vector2(0,1);strip.anchoredPosition=new Vector2(24,-174);strip.sizeDelta=new Vector2(570,45);
        }
        var button=strip.GetComponent<Button>()??strip.gameObject.AddComponent<Button>();button.targetGraphic=strip.GetComponent<Image>();if(button.targetGraphic!=null)button.targetGraphic.raycastTarget=true;
        ui.openButton=button;ui.stripLabel=Text("OwnedRelicsCount",strip,"유물 없음",20,Ink);
        Place(ui.stripLabel.rectTransform,0,0,0,1,10,0,125,0);ui.stripLabel.alignment=TextAlignmentOptions.Left;
        ui.stripIcons=new Image[10];
        for(int i=0;i<10;i++){var im=Panel("RelicIcon"+i,strip,Color.white);At(im.rectTransform,0,0,30,30);im.rectTransform.anchorMin=im.rectTransform.anchorMax=new Vector2(0,.5f);im.rectTransform.anchoredPosition=new Vector2(145+i*36,0);im.preserveAspect=true;im.raycastTarget=false;ui.stripIcons[i]=im;im.gameObject.SetActive(false);}
        var overlay=Panel("OwnedRelicsPanel",root,new Color(.015f,.025f,.035f,.93f));Stretch(overlay.rectTransform);overlay.raycastTarget=true;
        var window=Panel("OwnedRelicsWindow",overlay.transform,Slate);At(window.rectTransform,0,0,1540,860);
        TextAt("Title",window.transform,"보유 유물",38,Gold,0,370,1360,60);
        ui.bonusText=Text("RunGrowth",window.transform,"강화 효과",22,Ink);At(ui.bonusText.rectTransform,0,310,1400,55);
        ui.slots=new RelicCollectionUI.Slot[10];
        for(int i=0;i<10;i++)
        {
            var card=Panel("OwnedRelic"+i,window.transform,new Color32(48,66,67,255));At(card.rectTransform,-584+i%5*292,155-i/5*260,270,235);
            var icon=Panel("Icon",card.transform,Color.white);At(icon.rectTransform,0,55,92,92);icon.preserveAspect=true;
            var name=Text("Name",card.transform,"유물",22,Gold);At(name.rectTransform,0,-16,250,40);
            var desc=Text("Effect",card.transform,"효과",19,Ink);At(desc.rectTransform,0,-68,248,85);
            ui.slots[i]=new RelicCollectionUI.Slot{root=card.gameObject,icon=icon,nameText=name,description=desc};
        }
        ui.closeButton=Button("CloseOwnedRelics",window.transform,"닫기",0,-365,240,62);ui.panel=overlay.gameObject;overlay.gameObject.SetActive(false);
        EditorUtility.SetDirty(ui);
    }
    static void BuildReward(ForestExplorationUI owner,SerializedObject serial)
    {
        var site=(GameObject)serial.FindProperty("siteRoot").objectReferenceValue;
        var root=Rect("RelicRewardChoices",site.transform);Stretch(root);
        var ui=root.gameObject.AddComponent<RelicRewardUI>();ui.owner=owner;ui.library=library;ui.cards=new RelicRewardUI.Card[3];
        for(int i=0;i<3;i++)
        {
            var image=Panel("RelicRewardCard"+i,root,new Color32(52,70,70,255));At(image.rectTransform,-450+i*450,-15,410,340);image.raycastTarget=true;
            var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;
            var icon=Panel("Icon",image.transform,Color.white);At(icon.rectTransform,0,83,126,126);icon.preserveAspect=true;
            var name=Text("Name",image.transform,"유물 이름",28,Gold);At(name.rectTransform,0,-25,380,65);
            var desc=Text("Effect",image.transform,"유물 효과",24,Ink);At(desc.rectTransform,0,-102,370,100);
            ui.cards[i]=new RelicRewardUI.Card{root=image.gameObject,button=b,icon=icon,nameText=name,description=desc};
        }
        Bind(owner,"relicRewards",ui);root.gameObject.SetActive(false);
    }
    static void BuildTea(ForestExplorationUI owner,SerializedObject serial,Transform canvas)
    {
        var host=Rect("TeaBrewingController",canvas);Stretch(host);var ui=host.gameObject.AddComponent<TeaBrewingUI>();ui.owner=owner;
        var overlay=Panel("TeaBrewingPanel",host,new Color(.015f,.025f,.035f,.95f));Stretch(overlay.rectTransform);overlay.raycastTarget=true;
        var window=Panel("TeaBrewingWindow",overlay.transform,Slate);At(window.rectTransform,0,0,1560,900);
        TextAt("Title",window.transform,"재료로 차 끓이기",38,Gold,0,380,1400,60);
        TextAt("Guide",window.transform,"선택한 재료 1개가 가방에서 제거됩니다.\n공격 가능한 조합을 남기고, 한 장소에서 한 번만 마실 수 있습니다.",23,Ink,0,310,1440,90);
        ui.rows=new TeaBrewingUI.Row[IngredientCatalog.Count];
        for(int i=0;i<ui.rows.Length;i++)
        {
            var card=Panel("Tea_"+i,window.transform,new Color32(50,68,68,255));At(card.rectTransform,-500+i%3*500,160-i/3*175,470,155);card.raycastTarget=true;
            var b=card.gameObject.AddComponent<Button>();b.targetGraphic=card;
            var icon=Panel("IngredientIcon",card.transform,Color.white);At(icon.rectTransform,-180,0,82,82);icon.sprite=ingredients[i];icon.preserveAspect=true;
            var name=Text("IngredientName",card.transform,"재료",24,Gold);At(name.rectTransform,44,43,350,42);
            var effect=Text("TeaEffect",card.transform,"차 효과",20,Ink);At(effect.rectTransform,44,-22,350,95);
            ui.rows[i]=new TeaBrewingUI.Row{ingredient=IngredientCatalog.AllIngredients[i],button=b,icon=icon,nameText=name,effect=effect};
        }
        ui.closeButton=Button("CancelTea",window.transform,"취소",0,-375,260,62);ui.panel=overlay.gameObject;overlay.gameObject.SetActive(false);
        Bind(owner,"teaUI",ui);EditorUtility.SetDirty(ui);
    }
    static TMP_Dropdown Dropdown(string name,Transform parent,float x,float y,float w=400)
    {
        var go=TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources{
            standard=Skin("UISprite"),background=Skin("Background"),checkmark=Skin("Checkmark"),dropdown=Skin("DropdownArrow"),mask=Skin("UIMask")});
        go.name=name;go.transform.SetParent(parent,false);At(go.transform as RectTransform,x,y,w,56);
        foreach(var t in go.GetComponentsInChildren<TMP_Text>(true)){t.font=font;t.fontSize=24;t.color=new Color32(30,40,42,255);}
        var drop=go.GetComponent<TMP_Dropdown>();drop.options=new System.Collections.Generic.List<TMP_Dropdown.OptionData>{new TMP_Dropdown.OptionData("기본 1배"),new TMP_Dropdown.OptionData("빠르게 1.5배"),new TMP_Dropdown.OptionData("매우 빠르게 2배")};
        drop.template.sizeDelta=new Vector2(0,190);return drop;
    }
    static void BattleSpeed(Transform canvas)
    {
        var pause=UnityEngine.Object.FindAnyObjectByType<PauseMenuController>();var serial=new SerializedObject(pause);
        var status=(TMP_Text)serial.FindProperty("pauseStatusText").objectReferenceValue;var window=status.transform.parent;
        if(window.GetComponentInChildren<BattleSpeedControl>(true)!=null)return;
        // 기존 버튼 배치는 유지하고 우측에 독립된 설정 카드를 둔다.
        var box=Panel("BattleSpeedSettings",window,Slate);At(box.rectTransform,625,0,520,300);
        TextAt("SpeedTitle",box.transform,"전투 연출 속도",30,Gold,0,98,470,55);
        var drop=Dropdown("BattleSpeedDropdown",box.transform,0,12,440);
        var note=Text("SpeedSaveMessage",box.transform,"선택하면 저장됩니다. 일시정지는 유지됩니다.",21,Ink);At(note.rectTransform,0,-86,470,90);
        var component=box.gameObject.AddComponent<BattleSpeedControl>();component.dropdown=drop;component.message=note;EditorUtility.SetDirty(component);
    }
    static void TitleSpeed()
    {
        var ui=UnityEngine.Object.FindAnyObjectByType<TitleSettingsUI>();var data=new SerializedObject(ui);
        if(data.FindProperty("battleSpeed").objectReferenceValue!=null)return;
        var note=(TMP_Text)data.FindProperty("messageText").objectReferenceValue;var window=note.transform.parent as RectTransform;window.sizeDelta=new Vector2(1040,860);
        foreach(var text in window.GetComponentsInChildren<TMP_Text>(true))
        {
            if(text.name=="SettingsTitle")At(text.rectTransform,0,350,900,70);
            else if(text.name=="AudioLabel")At(text.rectTransform,-300,230,250,52);
            else if(text.name=="VolumeValue")At(text.rectTransform,390,230,120,52);
            else if(text.name=="ScreenLabel")At(text.rectTransform,-300,110,250,52);
            else if(text.name=="ResolutionLabel")At(text.rectTransform,-300,-10,250,52);
        }
        var volume=(Slider)data.FindProperty("masterVolume").objectReferenceValue;At(volume.transform as RectTransform,70,230,480,42);
        var fullscreen=(Toggle)data.FindProperty("fullscreen").objectReferenceValue;At(fullscreen.transform as RectTransform,120,110,540,54);
        var resolution=(TMP_Dropdown)data.FindProperty("resolution").objectReferenceValue;At(resolution.transform as RectTransform,120,-10,540,60);
        TextAt("BattleSpeedLabel",window,"전투 속도",30,Ink,-300,-130,250,52);
        var drop=Dropdown("BattleSpeedDropdown",window,120,-130,540);Bind(ui,"battleSpeed",drop);
        At(note.rectTransform,0,-242,930,78);
        foreach(string field in new[]{"defaultsButton","closeButton","applyButton"})
        {var b=(Button)data.FindProperty(field).objectReferenceValue;var r=b.transform as RectTransform;r.anchoredPosition=new Vector2(r.anchoredPosition.x,-350);}
    }
    static void Bind(UnityEngine.Object owner,string field,UnityEngine.Object value){var data=new SerializedObject(owner);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(owner);}
    static Sprite Skin(string name)=>AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/"+name+".psd");
    static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return go.transform as RectTransform;}
    static Image Panel(string name,Transform parent,Color color){var im=Rect(name,parent).gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;return im;}
    static TMP_Text Text(string name,Transform parent,string text,float size,Color color){var t=Rect(name,parent).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static TMP_Text TextAt(string name,Transform parent,string text,float size,Color color,float x,float y,float w,float h){var t=Text(name,parent,text,size,color);At(t.rectTransform,x,y,w,h);return t;}
    static Button Button(string name,Transform parent,string text,float x,float y,float w,float h){var image=Panel(name,parent,new Color32(65,85,85,255));At(image.rectTransform,x,y,w,h);image.raycastTarget=true;var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;var label=Text("Label",image.transform,text,26,Ink);Stretch(label.rectTransform);return b;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
    static void Place(RectTransform r,float ax,float ay,float bx,float by,float l,float b,float rr,float t){r.anchorMin=new Vector2(ax,ay);r.anchorMax=new Vector2(bx,by);r.offsetMin=new Vector2(l,b);r.offsetMax=new Vector2(rr,t);}
}
