using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

// 원본 시트는 그대로 두고 Sprite Rect, 씬, 프리팹에 연결을 저장한다.
public static class SelectedAudioMapInstaller
{
    public const string MapPath="Assets/Art/UI/MAP.png";
    public const string AudioRoot="Assets/Audio_Selected/";
    const string NodePath="Assets/Prefabs/ForestMapNode.prefab";
    static Sprite[] parts;
    static Sprite Part(string name)=>parts.Single(s=>s.name==name);
    static readonly Color Ink=new Color32(48,43,38,255);
    [MenuItem("Tools/안개숲/선택 효과음 3종과 MAP 원화 적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        AssetDatabase.Refresh();ImportMap();InstallAudioLibrary();InstallNode();
        foreach(string sceneName in new[]{"Exploration","BattleTest"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");
            foreach(var root in scene.GetRootGameObjects())foreach(var map in root.GetComponentsInChildren<HorizontalForestMapUI>(true))InstallMap(map);
            if(sceneName=="Exploration")
            {
                var owner=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();
                ButtonArt(Ref<Button>(owner,"closeJournalButton"),"MAP_Back",104,48);
            }
            else
            {
                var owner=UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();
                ButtonArt(Ref<Button>(owner,"closeButton"),"MAP_Close",48,48);
            }
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("씬 저장 실패: "+sceneName);
        }
        AssetDatabase.SaveAssets();Debug.Log("PASS SELECTED AUDIO MAP INSTALL: four cues including existing click; 12 MAP slices; three editable maps and node prefab");
    }
    public static GameAudioLibrary InstallAudioLibrary()
    {
        var library=AssetDatabase.LoadAssetAtPath<GameAudioLibrary>("Assets/Audio_Kenney/GameAudioLibrary.asset");
        if(library==null)throw new Exception("기존 공용 효과음 목록이 없습니다.");
        var click=library.Find(GameSfx.UiClick);if(click==null||click.clips==null||click.clips.Length==0)throw new Exception("기존 버튼 효과음이 없습니다.");
        library.cues=new[]{click,Cue(GameSfx.PotionThrow,"PotionThrow_715784",.28f),Cue(GameSfx.Hit,"Hit_118513",.38f),Cue(GameSfx.Coin,"Coin_566201",.30f)};
        EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();return library;
    }
    static GameAudioLibrary.Cue Cue(GameSfx sound,string file,float volume)
    {
        string path=AudioRoot+"Clips/"+file+".mp3";
        var importer=AssetImporter.GetAtPath(path) as AudioImporter;if(importer==null)throw new Exception("효과음 없음: "+path);
        var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.preloadAudioData=true;
        importer.defaultSampleSettings=settings;importer.forceToMono=true;importer.loadInBackground=false;importer.SaveAndReimport();
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);if(clip==null)throw new Exception("음원 가져오기 실패: "+path);
        return new GameAudioLibrary.Cue{sound=sound,clips=new[]{clip},volume=volume,pitchVariation=0,minimumInterval=.06f,menuSound=false};
    }
    static void ImportMap()
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(MapPath);if(importer==null)throw new Exception("MAP.png 없음");
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
        var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var existing=provider.GetSpriteRects();
        Func<string,int,int,int,int,Vector4,SpriteRect> rect=(name,x,top,w,h,border)=>new SpriteRect{name=name,rect=new Rect(x,623-top-h,w,h),border=border,pivot=new Vector2(.5f,.5f),alignment=SpriteAlignment.Center,spriteID=existing.FirstOrDefault(r=>r.name==name)?.spriteID??GUID.Generate()};
        var zero=Vector4.zero;
        var slices=new[]{
            rect("MAP_Paper",36,95,220,97,new Vector4(14,12,14,12)),
            rect("MAP_LeftRoll",359,79,30,127,new Vector4(8,20,8,20)),
            rect("MAP_RightRoll",571,79,30,127,new Vector4(8,20,8,20)),
            rect("MAP_TornEdge",801,78,20,128,new Vector4(0,18,0,18)),
            rect("MAP_Node",92,290,74,74,zero),
            rect("MAP_EliteNode",320,285,81,83,zero),
            rect("MAP_Available",561,302,51,48,zero),
            rect("MAP_Visited",782,302,55,45,zero),
            rect("MAP_Current",86,459,86,86,zero),
            rect("MAP_Plate",274,462,178,76,new Vector4(12,12,12,12)),
            rect("MAP_Close",562,473,54,52,zero),
            rect("MAP_Back",755,473,114,53,zero)};
        provider.SetSpriteRects(slices);
        var names=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        names.SetNameFileIdPairs(slices.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();parts=AssetDatabase.LoadAllAssetsAtPath(MapPath).OfType<Sprite>().ToArray();
        if(parts.Length!=12)throw new Exception("MAP 파츠 수 오류");
    }
    static void InstallNode()
    {
        var prefab=PrefabUtility.LoadPrefabContents(NodePath);
        try
        {
            foreach(var node in prefab.GetComponentsInChildren<ForestMapNodeView>(true))Node(node);
            PrefabUtility.SaveAsPrefabAsset(prefab,NodePath);
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
    }
    static void Node(ForestMapNodeView node)
    {
        var root=(RectTransform)node.transform;
        var current=ChildImage("CurrentRing",root);At(current.rectTransform,0,0,86,86);Art(current,"MAP_Current");current.enabled=false;current.transform.SetAsFirstSibling();
        var ring=ChildImage("NodeRing",root);At(ring.rectTransform,0,0,76,76);Art(ring,"MAP_Node");ring.raycastTarget=true;ring.transform.SetSiblingIndex(1);
        var marker=ChildImage("AvailableMarker",root);At(marker.rectTransform,0,50,20,19);Art(marker,"MAP_Available");marker.enabled=false;
        var visited=ChildImage("VisitedMark",root);At(visited.rectTransform,27,-28,24,20);Art(visited,"MAP_Visited");visited.enabled=false;
        Bind(node,"nodeRing",ring);Bind(node,"currentRing",current);Bind(node,"availableMarker",marker);Bind(node,"visitedMark",visited);Bind(node,"normalRingSprite",Part("MAP_Node"));Bind(node,"eliteRingSprite",Part("MAP_EliteNode"));
        var shape=node.GetComponent<ForestMapNodeGraphic>();if(shape!=null)shape.enabled=false;
        var button=node.GetComponent<Button>();button.targetGraphic=ring;button.transition=Selectable.Transition.None;
        var kind=Ref<TMP_Text>(node,"kindLabel");kind.color=Ink;kind.fontSize=20;kind.transform.SetAsLastSibling();
        var state=Ref<TMP_Text>(node,"stateLabel");state.color=Ink;state.transform.SetAsLastSibling();
        EditorUtility.SetDirty(node);EditorUtility.SetDirty(button);
    }
    static void InstallMap(HorizontalForestMapUI map)
    {
        var sheet=Ref<RectTransform>(map,"sheet");
        Art(sheet.Find("PlainPaper").GetComponent<Image>(),"MAP_Paper",true);
        foreach(string n in new[]{"TopRule","BottomRule"}){var t=sheet.Find(n);if(t!=null)t.gameObject.SetActive(false);}
        foreach(string field in new[]{"leftRoll","rightRoll"})
        {
            var roll=Ref<RectTransform>(map,field);Art(roll.GetComponent<Image>(),field=="leftRoll"?"MAP_LeftRoll":"MAP_RightRoll",true);roll.sizeDelta=new Vector2(36,roll.sizeDelta.y);
            foreach(Transform child in roll)child.gameObject.SetActive(false);
        }
        // 종이 가장자리도 별도 Image라 Canvas에서 두께와 알파를 수정할 수 있다.
        var edge=ChildImage("PaperTornEdge",sheet);Art(edge,"MAP_TornEdge",true);edge.transform.SetSiblingIndex(1);
        edge.rectTransform.anchorMin=new Vector2(1,0);edge.rectTransform.anchorMax=new Vector2(1,1);edge.rectTransform.pivot=new Vector2(1,.5f);
        edge.rectTransform.offsetMin=new Vector2(-12,0);edge.rectTransform.offsetMax=Vector2.zero;
        foreach(var node in map.GetComponentsInChildren<ForestMapNodeView>(true))Node(node);
        var details=Ref<TMP_Text>(map,"detailText");details.color=new Color32(235,229,216,255);details.fontSize=20;details.raycastTarget=false;
        var plate=ChildImage("MapDetailPlate",map.transform);Art(plate,"MAP_Plate",true);
        var d=details.rectTransform;var r=plate.rectTransform;r.anchorMin=d.anchorMin;r.anchorMax=d.anchorMax;r.pivot=d.pivot;r.offsetMin=d.offsetMin;r.offsetMax=d.offsetMax;
        plate.transform.SetSiblingIndex(details.transform.GetSiblingIndex());details.transform.SetAsLastSibling();
        details.margin=new Vector4(18,6,18,6);
        details.gameObject.SetActive(false);plate.gameObject.SetActive(false);
        var entrance=Ref<RectTransform>(map,"entrance").GetComponent<Image>();Art(entrance,"MAP_Current");entrance.rectTransform.sizeDelta=new Vector2(22,22);
        var data=new SerializedObject(map);data.FindProperty("unopenedLine").colorValue=new Color32(75,66,54,125);data.FindProperty("availableLine").colorValue=new Color32(49,94,70,255);data.FindProperty("visitedLine").colorValue=new Color32(159,120,60,255);data.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(map);
    }
    static void ButtonArt(Button button,string part,float width,float height)
    {
        var image=button.targetGraphic as Image;if(image==null)return;Art(image,part);image.raycastTarget=true;
        button.transition=Selectable.Transition.ColorTint;
        var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color32(240,226,198,255);colors.pressedColor=new Color32(180,164,143,255);colors.selectedColor=colors.highlightedColor;button.colors=colors;
        foreach(var t in button.GetComponentsInChildren<TMP_Text>(true))t.gameObject.SetActive(false);
        var rect=(RectTransform)button.transform;
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
        if(part=="MAP_Back")
        {rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;rect.sizeDelta=new Vector2(width,height);rect.anchoredPosition=new Vector2(-20,-10);}
        EditorUtility.SetDirty(button);
    }
    static void Art(Image image,string name,bool sliced=false)
    {
        image.sprite=Part(name);image.overrideSprite=null;image.color=Color.white;image.type=sliced?Image.Type.Sliced:Image.Type.Simple;image.preserveAspect=!sliced;image.raycastTarget=false;
        var outline=image.GetComponent<Outline>();if(outline!=null)UnityEngine.Object.DestroyImmediate(outline);
    }
    static Image ChildImage(string name,Transform parent)
    {
        var child=parent.Find(name);if(child==null){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=5;go.transform.SetParent(parent,false);child=go.transform;}
        return child.GetComponent<Image>();
    }
    static void At(RectTransform r,float x,float y,float width,float height)
    {r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(width,height);r.localScale=Vector3.one;}
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
    static void Bind(UnityEngine.Object o,string n,UnityEngine.Object v){var d=new SerializedObject(o);d.FindProperty(n).objectReferenceValue=v;d.ApplyModifiedPropertiesWithoutUndo();}
}
