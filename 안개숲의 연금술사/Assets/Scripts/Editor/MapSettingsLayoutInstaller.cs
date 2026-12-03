using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

// 변경한 외형과 배치는 씬에 저장한다. 설정 값과 기존 이벤트 연결은 유지한다.
public static class MapSettingsLayoutInstaller
{
    public const string SettingPath="Assets/Art/UI/SETTING.png";
    static Sprite[] setting;
    static Sprite Part(int index)=>setting.Single(s=>s.name=="SETTING_"+index);
    static readonly Color Ivory=new Color32(234,229,216,255);
    [MenuItem("Tools/안개숲/지도 안내 제거와 설정 원화·상단 배치 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        AssetDatabase.Refresh();Import();
        foreach(string name in new[]{"Title","BattleTest","Exploration"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            foreach(var root in scene.GetRootGameObjects())foreach(var map in root.GetComponentsInChildren<HorizontalForestMapUI>(true))HideMapDetails(map);
            if(name=="Title")
            {
                var ui=UnityEngine.Object.FindAnyObjectByType<TitleSettingsUI>(FindObjectsInactive.Include);
                SliderArt(Ref<Slider>(ui,"masterVolume"));ToggleArt(Ref<Toggle>(ui,"fullscreen"));
                DropdownSpacing(Ref<TMP_Dropdown>(ui,"resolution"),4);DropdownSpacing(Ref<TMP_Dropdown>(ui,"battleSpeed"),3);
            }
            if(name=="BattleTest")
            {
                TopBar(UnityEngine.Object.FindAnyObjectByType<BattleHudUI>(FindObjectsInactive.Include));
                var ui=UnityEngine.Object.FindAnyObjectByType<PauseSettingsUI>(FindObjectsInactive.Include);SliderArt(ui.volume);
                foreach(var speed in UnityEngine.Object.FindObjectsByType<BattleSpeedControl>(FindObjectsInactive.Include))DropdownSpacing(speed.dropdown,3);
            }
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("씬 저장 실패: "+name);
        }
        AssetDatabase.SaveAssets();Debug.Log("PASS MAP SETTINGS LAYOUT INSTALL: map detail text/plate hidden in three views, header armor removed/coins moved/map shifted, SETTING sliders/toggle and 56px dropdown rows saved");
    }
    static void Import()
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(SettingPath);if(importer==null)throw new Exception("SETTING.png 없음");
        importer.textureType=TextureImporterType.Sprite;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;
        var f=new SpriteDataProviderFactories();f.Init();var p=f.GetSpriteEditorDataProviderFromObject(importer);p.InitSpriteEditorDataProvider();var rects=p.GetSpriteRects();
        if(rects.Length!=4)throw new Exception("기존 SETTING 파츠 4개를 확인해주세요.");
        foreach(var rect in rects){rect.pivot=new Vector2(.5f,.5f);rect.alignment=SpriteAlignment.Center;rect.border=rect.name=="SETTING_0"||rect.name=="SETTING_1"?new Vector4(6,0,6,0):Vector4.zero;}
        p.SetSpriteRects(rects);p.Apply();importer.SaveAndReimport();setting=AssetDatabase.LoadAllAssetsAtPath(SettingPath).OfType<Sprite>().ToArray();
    }
    public static void HideMapDetails(HorizontalForestMapUI map)
    {
        var text=Ref<TMP_Text>(map,"detailText");if(text!=null)text.gameObject.SetActive(false);
        var plate=map.transform.Find("MapDetailPlate");if(plate!=null)plate.gameObject.SetActive(false);
    }
    public static void TopBar(BattleHudUI hud)
    {
        var top=hud.transform.Find("TopBar");var shield=top.Find("ShieldIcon");if(shield!=null)shield.gameObject.SetActive(false);
        var armor=Ref<TMP_Text>(hud,"armorText");if(armor!=null)armor.gameObject.SetActive(false);
        var coin=Ref<TMP_Text>(hud,"coinText").transform.parent as RectTransform;At(coin,416-960,0,150,52);
        var map=Ref<Button>(hud,"mapButton");At((RectTransform)map.transform,1405-960,0,84,52);
    }
    static void SliderArt(Slider slider)
    {
        Canvas.ForceUpdateCanvases();var root=(RectTransform)slider.transform;
        var fill=slider.fillRect.GetComponent<Image>();var handle=slider.handleRect.GetComponent<Image>();
        var background=slider.transform.Find("Background")?.GetComponent<Image>()??slider.transform.Find("Track")?.GetComponent<Image>();
        if(background==null)throw new Exception("음량 바 배경 없음: "+slider.name);
        SpriteArt(background,Part(0),true);BarArea(background.rectTransform,12);
        if(slider.fillRect.parent!=slider.transform)BarArea((RectTransform)slider.fillRect.parent,12);
        SpriteArt(fill,Part(1),true);slider.fillRect.offsetMin=slider.fillRect.offsetMax=Vector2.zero;
        var handleArea=(RectTransform)slider.handleRect.parent;
        if(handleArea!=root){handleArea.anchorMin=Vector2.zero;handleArea.anchorMax=Vector2.one;handleArea.offsetMin=handleArea.offsetMax=Vector2.zero;}
        SpriteArt(handle,Part(2));handle.raycastTarget=true;
        Canvas.ForceUpdateCanvases();slider.handleRect.sizeDelta=new Vector2(38,22-handleArea.rect.height);slider.handleRect.anchoredPosition=Vector2.zero;slider.handleRect.pivot=new Vector2(.5f,.5f);
        slider.targetGraphic=handle;slider.transition=Selectable.Transition.ColorTint;
        var colors=slider.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color32(248,240,222,255);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color32(177,165,145,255);slider.colors=colors;
        float v=slider.value;slider.SetValueWithoutNotify(v>.5f?v-.001f:v+.001f);slider.SetValueWithoutNotify(v);EditorUtility.SetDirty(slider);
    }
    static void BarArea(RectTransform r,float height)
    {r.anchorMin=new Vector2(0,.5f);r.anchorMax=new Vector2(1,.5f);r.pivot=new Vector2(.5f,.5f);r.offsetMin=new Vector2(0,-height/2);r.offsetMax=new Vector2(0,height/2);}
    static void ToggleArt(Toggle toggle)
    {
        var background=toggle.graphic.transform.parent.GetComponent<Image>();if(background==null)throw new Exception("전체화면 체크박스 배경 없음");
        SpriteArt(background,Part(3));background.raycastTarget=true;toggle.targetGraphic=background;toggle.graphic.color=Ivory;
        var check=toggle.graphic.rectTransform;check.anchorMin=check.anchorMax=check.pivot=new Vector2(.5f,.5f);check.anchoredPosition=Vector2.zero;check.sizeDelta=new Vector2(22,22);
        EditorUtility.SetDirty(toggle);
    }
    static void DropdownSpacing(TMP_Dropdown drop,int rows)
    {
        if(drop==null)return;
        var template=drop.template;template.anchorMin=new Vector2(0,0);template.anchorMax=new Vector2(1,0);template.pivot=new Vector2(.5f,1);template.anchoredPosition=new Vector2(0,-8);template.sizeDelta=new Vector2(0,rows*56+16);
        var templateImage=template.GetComponent<Image>();if(templateImage!=null){templateImage.color=Color.white;templateImage.raycastTarget=true;}
        var item=template.GetComponentsInChildren<Toggle>(true).Single();var itemRect=(RectTransform)item.transform;var content=(RectTransform)itemRect.parent;
        // TMP_Dropdown이 직접 항목을 배치한다. 별도 LayoutGroup을 겹쳐 사용하지 않는다.
        var layout=content.GetComponent<LayoutGroup>();if(layout!=null)UnityEngine.Object.DestroyImmediate(layout);
        var fitter=content.GetComponent<ContentSizeFitter>();if(fitter!=null)UnityEngine.Object.DestroyImmediate(fitter);
        content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;content.sizeDelta=new Vector2(0,72);
        itemRect.anchorMin=new Vector2(0,.5f);itemRect.anchorMax=new Vector2(1,.5f);itemRect.pivot=new Vector2(.5f,.5f);itemRect.anchoredPosition=Vector2.zero;itemRect.sizeDelta=new Vector2(0,56);
        var bg=item.targetGraphic as Image;
        if(bg!=null)
        {
            var plate=AssetDatabase.LoadAllAssetsAtPath(SelectedAudioMapInstaller.MapPath).OfType<Sprite>().Single(s=>s.name=="MAP_Plate");SpriteArt(bg,plate,true);bg.raycastTarget=true;
            bg.rectTransform.anchorMin=Vector2.zero;bg.rectTransform.anchorMax=Vector2.one;bg.rectTransform.offsetMin=new Vector2(4,4);bg.rectTransform.offsetMax=new Vector2(-4,-4);
        }
        var colors=item.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color32(189,201,195,255);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color32(145,160,151,255);item.colors=colors;
        Text(drop.itemText,42,18);Text(drop.captionText,30,48);
        if(item.graphic!=null){var r=item.graphic.rectTransform;r.anchorMin=r.anchorMax=new Vector2(0,.5f);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(22,0);r.sizeDelta=new Vector2(18,18);item.graphic.color=Ivory;item.graphic.raycastTarget=false;}
        var scroll=template.GetComponent<ScrollRect>();
        if(scroll!=null&&scroll.viewport!=null)
        {
            var viewport=scroll.viewport;viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=Vector2.zero;viewport.offsetMax=Vector2.zero;
            if(rows==3){if(scroll.verticalScrollbar!=null)scroll.verticalScrollbar.gameObject.SetActive(false);scroll.verticalScrollbar=null;}
        }
        template.gameObject.SetActive(false);EditorUtility.SetDirty(drop);EditorUtility.SetDirty(item);
    }
    static void Text(TMP_Text t,float left,float right)
    {
        if(t==null)return;var r=t.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(left,4);r.offsetMax=new Vector2(-right,-4);
        t.color=Ivory;t.fontSize=24;t.enableAutoSizing=true;t.fontSizeMin=22;t.fontSizeMax=24;t.alignment=TextAlignmentOptions.MidlineLeft;t.textWrappingMode=TextWrappingModes.NoWrap;t.raycastTarget=false;
    }
    static void SpriteArt(Image image,Sprite sprite,bool sliced=false)
    {image.sprite=sprite;image.overrideSprite=null;image.color=Color.white;image.type=sliced?Image.Type.Sliced:Image.Type.Simple;image.preserveAspect=!sliced;image.raycastTarget=false;}
    static void At(RectTransform r,float x,float y,float w,float h)
    {r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
}
