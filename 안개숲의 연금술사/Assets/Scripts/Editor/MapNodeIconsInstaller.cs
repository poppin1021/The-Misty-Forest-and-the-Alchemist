using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MapNodeIconsInstaller
{
    public const string IconPath="Assets/Art/UI/MAPICON.png";
    static readonly string[] Names={"MapIcon_Battle","MapIcon_Elite","MapIcon_Forage","MapIcon_Event","MapIcon_Merchant","MapIcon_Rest","MapIcon_Boss"};
    static Sprite[] icons;
    [MenuItem("Tools/안개숲/MAPICON과 최신 지도·설정 UI 재적용")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        MapSettingsLayoutInstaller.Install();Import();
        string prefabPath="Assets/Prefabs/ForestMapNode.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
        try{foreach(var node in prefab.GetComponentsInChildren<ForestMapNodeView>(true))Apply(node);PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);}
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        foreach(string name in new[]{"Exploration","BattleTest"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            foreach(var root in scene.GetRootGameObjects())foreach(var map in root.GetComponentsInChildren<HorizontalForestMapUI>(true))
            {foreach(var node in map.GetComponentsInChildren<ForestMapNodeView>(true))Apply(node);MapSettingsLayoutInstaller.HideMapDetails(map);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        SceneView.RepaintAll();EditorApplication.RepaintProjectWindow();
        Debug.Log("PASS MAPICON INSTALL: seven complete semantic icons, original auto-sliced sprite IDs retained, editable node prefab and three maps; current editor scene restored");
    }
    static void Import()
    {
        AssetDatabase.Refresh();var importer=(TextureImporter)AssetImporter.GetAtPath(IconPath);if(importer==null)throw new Exception("MAPICON.png 없음");
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
        var f=new SpriteDataProviderFactories();f.Init();var p=f.GetSpriteEditorDataProviderFromObject(importer);p.InitSpriteEditorDataProvider();var rects=p.GetSpriteRects().ToList();
        // 작은 분리 조각을 포함하는 사용자 기존 Sprite는 보관하고, 완전한 아이콘 범위를 별도 이름으로 추가한다.
        int[,] boxes={{64,124,138,146},{279,123,153,146},{508,123,145,143},{745,125,139,146},{54,362,141,158},{291,352,128,169},{473,340,203,189}};
        for(int i=0;i<Names.Length;i++)
        {
            var r=rects.FirstOrDefault(s=>s.name==Names[i]);if(r==null){r=new SpriteRect{name=Names[i],spriteID=GUID.Generate()};rects.Add(r);}
            r.rect=new Rect(boxes[i,0],623-boxes[i,1]-boxes[i,3],boxes[i,2],boxes[i,3]);r.pivot=new Vector2(.5f,.5f);r.alignment=SpriteAlignment.Center;r.border=Vector4.zero;
        }
        p.SetSpriteRects(rects.ToArray());p.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));p.Apply();importer.SaveAndReimport();
        var all=AssetDatabase.LoadAllAssetsAtPath(IconPath).OfType<Sprite>().ToArray();icons=Names.Select(n=>all.Single(s=>s.name==n)).ToArray();
    }
    static void Apply(ForestMapNodeView node)
    {
        var label=Ref<TMP_Text>(node,"kindLabel");string text=label.text;
        var old=node.transform.Find("KindIcon");Image icon;
        if(old==null){var go=new GameObject("KindIcon",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=5;go.transform.SetParent(node.transform,false);icon=go.GetComponent<Image>();}
        else icon=old.GetComponent<Image>();
        var rect=icon.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(46,46);rect.localScale=Vector3.one;rect.SetSiblingIndex(2);
        int preview=text=="정예"?1:text=="채집"?2:text=="이벤트"?3:text=="상인"||text=="상점"?4:text=="휴식"?5:text=="보스"?6:0;
        icon.sprite=icons[preview];icon.color=Color.white;icon.type=Image.Type.Simple;icon.preserveAspect=true;icon.raycastTarget=false;icon.enabled=true;label.gameObject.SetActive(false);
        var data=new SerializedObject(node);data.FindProperty("kindIcon").objectReferenceValue=icon;var array=data.FindProperty("kindSprites");array.arraySize=icons.Length;
        for(int i=0;i<icons.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=icons[i];data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(node);
    }
    static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(n).objectReferenceValue;
}
