using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

public static class ForestImageMapInstaller
{
    const string Folder="Assets/Art/UI/ForestMaps/";
    static TMP_FontAsset font;static ForestMapArt art;
    static readonly Color Ink=new Color32(239,234,219,255);
    [MenuItem("Tools/안개숲/그림 지도와 갈림길 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        ImportArt();ConnectBattle();ConnectExploration();AssetDatabase.SaveAssets();
        Debug.Log("PASS IMAGE MAP INSTALL: Canvas map nodes, crossroads illustration and permadeath result connected");
    }
    static void ImportArt()
    {
        foreach(string file in new[]{"ForestJourneyMap_Temp.png","ForestCrossroads_Temp.png","ForestMapIcons_Temp.png"})
        {
            var t=(TextureImporter)AssetImporter.GetAtPath(Folder+file);t.textureType=TextureImporterType.Sprite;
            t.spriteImportMode=file.Contains("Icons")?SpriteImportMode.Multiple:SpriteImportMode.Single;
            t.alphaIsTransparency=true;t.mipmapEnabled=false;t.textureCompression=TextureImporterCompression.Uncompressed;
            t.isReadable=file.Contains("Icons");t.maxTextureSize=2048;t.SaveAndReimport();
        }
        string path=Folder+"ForestMapIcons_Temp.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();int cw=texture.width/4,ch=texture.height/2;
        var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
        var previous=provider.GetSpriteRects();string[] ids={"battle","elite","forage","event","merchant","rest","boss","unknown"};var rects=new SpriteRect[8];
        for(int i=0;i<8;i++)
        {
            int ox=i%4*cw,oy=(1-i/4)*ch,minX=cw,minY=ch,maxX=0,maxY=0;
            for(int y=0;y<ch;y++)for(int x=0;x<cw;x++)if(pixels[(y+oy)*texture.width+x+ox].a>170)
            {minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
            minX=Math.Max(0,minX-6);minY=Math.Max(0,minY-6);maxX=Math.Min(cw-1,maxX+6);maxY=Math.Min(ch-1,maxY+6);
            rects[i]=new SpriteRect{name=ids[i],rect=new Rect(ox+minX,oy+minY,maxX-minX+1,maxY-minY+1),pivot=new Vector2(.5f,.5f),alignment=SpriteAlignment.Center,
                spriteID=previous.FirstOrDefault(r=>r.name==ids[i])?.spriteID??GUID.Generate()};
        }
        provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply();importer.SaveAndReimport();
        art=AssetDatabase.LoadAssetAtPath<ForestMapArt>(Folder+"ForestMapArt_Temp.asset");
        if(art==null){art=ScriptableObject.CreateInstance<ForestMapArt>();AssetDatabase.CreateAsset(art,Folder+"ForestMapArt_Temp.asset");}
        art.mapBackground=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"ForestJourneyMap_Temp.png");
        art.crossroadsBackground=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"ForestCrossroads_Temp.png");
        var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        art.kindIcons=ids.Take(7).Select(id=>sprites.First(s=>s.name==id)).ToArray();art.unknownIcon=sprites.First(s=>s.name=="unknown");EditorUtility.SetDirty(art);
    }
    static void ConnectBattle()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var hud=UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();var fields=new SerializedObject(hud);
        var page=(RectTransform)fields.FindProperty("mapPage").objectReferenceValue;
        var label=(TMP_Text)fields.FindProperty("mapLocationText").objectReferenceValue;label.transform.parent.gameObject.SetActive(false);
        var map=page.GetComponentInChildren<ForestMapUI>(true)??BuildMap(page);
        Bind(fields,"forestMap",map);fields.ApplyModifiedPropertiesWithoutUndo();
        var result=UnityEngine.Object.FindAnyObjectByType<BattleResultController>();var data=new SerializedObject(result);
        var retry=(Button)data.FindProperty("retryButton").objectReferenceValue;
        if(retry!=null){retry.onClick=new Button.ButtonClickedEvent();retry.gameObject.SetActive(false);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    static void ConnectExploration()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");
        var ui=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();var fields=new SerializedObject(ui);
        var background=UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(i=>i.name=="ForestBackground");background.sprite=art.crossroadsBackground;
        var trail=(ForestTrailGraphic)fields.FindProperty("trails").objectReferenceValue;trail.gameObject.SetActive(false);
        var record=(TMP_Text)fields.FindProperty("journalText").objectReferenceValue;record.gameObject.SetActive(false);
        var parent=record.transform.parent;var map=parent.GetComponentInChildren<ForestMapUI>(true);
        if(map==null){map=BuildMap(parent);Place((RectTransform)map.transform,0,0,1,1,24,24,-24,-100);}
        Bind(fields,"journalMap",map);fields.ApplyModifiedPropertiesWithoutUndo();
        var choices=ui.GetComponentsInChildren<ForestRouteChoice>(true);
        foreach(var choice in choices)
        {
            var data=new SerializedObject(choice);var root=(RectTransform)choice.transform;
            root.anchorMin=root.anchorMax=new Vector2(root.anchorMin.x,.56f);root.sizeDelta=new Vector2(420,240);
            root.GetComponent<Image>().color=new Color(0,0,0,0);
            var icon=FindChild<Image>(root,"DestinationIcon");
            if(icon==null)
            {
                var plate=Panel("DestinationCaptionPlate",root,new Color(.04f,.09f,.10f,.84f));At(plate.rectTransform,0,-70,400,86);plate.transform.SetAsFirstSibling();
                icon=Panel("DestinationIcon",root,Color.white);icon.preserveAspect=true;icon.sprite=art.Icon(ForestNodeKind.Battle);At(icon.rectTransform,0,35,108,108);
            }
            var title=(TMP_Text)data.FindProperty("titleText").objectReferenceValue;title.fontSize=27;At(title.rectTransform,0,-48,390,43);
            var kind=(TMP_Text)data.FindProperty("detailText").objectReferenceValue;kind.fontSize=21;At(kind.rectTransform,0,-88,390,34);
            Bind(data,"mapArt",art);Bind(data,"destinationIcon",icon);data.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    static ForestMapUI BuildMap(Transform parent)
    {
        var root=Rect("IllustratedForestMap",parent);Place(root,0,0,1,1,0,0,0,0);
        var background=Panel("MapIllustration",root,Color.white);background.sprite=art.mapBackground;Place(background.rectTransform,0,.14f,1,1,0,0,0,0);
        var shade=Panel("MapShade",background.transform,new Color(.015f,.025f,.03f,.18f));Place(shade.rectTransform,0,0,1,1,0,0,0,0);
        var ui=root.gameObject.AddComponent<ForestMapUI>();var data=new SerializedObject(ui);Bind(data,"art",art);
        var points=new[]{new Vector2(.11f,.18f),new Vector2(.23f,.47f),new Vector2(.37f,.25f),new Vector2(.50f,.60f),new Vector2(.65f,.36f),new Vector2(.78f,.65f),new Vector2(.90f,.82f)};
        var nodes=data.FindProperty("nodes");nodes.arraySize=7;
        var circle=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        for(int i=0;i<7;i++)
        {
            var marker=Panel("Place"+(i+1),background.transform,new Color32(35,36,49,220));marker.sprite=circle;marker.raycastTarget=true;
            var rect=marker.rectTransform;rect.anchorMin=rect.anchorMax=points[i];rect.sizeDelta=new Vector2(84,84);
            var button=marker.gameObject.AddComponent<Button>();button.targetGraphic=marker;
            var icon=Panel("PlaceIcon",rect,Color.white);icon.sprite=art.unknownIcon;icon.preserveAspect=true;At(icon.rectTransform,0,0,64,64);
            var plate=Panel("CaptionPlate",rect,new Color(.025f,.045f,.05f,.88f));At(plate.rectTransform,0,-70,166,63);
            var label=Text("PlaceLabel",rect,(i+1)+". 미확인",21,Ink);At(label.rectTransform,0,-57,166,30);
            var status=Text("VisitState",rect,"안개 속",17,new Color32(214,189,138,255));At(status.rectTransform,0,-83,166,24);
            var node=nodes.GetArrayElementAtIndex(i);node.FindPropertyRelative("frame").objectReferenceValue=marker;node.FindPropertyRelative("icon").objectReferenceValue=icon;
            node.FindPropertyRelative("label").objectReferenceValue=label;node.FindPropertyRelative("status").objectReferenceValue=status;node.FindPropertyRelative("button").objectReferenceValue=button;
        }
        var entrance=Panel("ForestEntrance",background.transform,new Color32(184,143,66,255));entrance.sprite=circle;entrance.rectTransform.anchorMin=entrance.rectTransform.anchorMax=new Vector2(.035f,.055f);entrance.rectTransform.sizeDelta=new Vector2(20,20);Bind(data,"entranceMarker",entrance);
        var name=Text("EntranceLabel",entrance.transform,"숲 입구",18,Ink);At(name.rectTransform,33,-20,95,26);
        var detail=Text("MapDetails",root,"장소 표식을 눌러 지나온 길을 살펴보세요.",23,Ink);Place(detail.rectTransform,0,0,1,.14f,18,0,-18,-4);Bind(data,"detailText",detail);
        data.ApplyModifiedPropertiesWithoutUndo();return ui;
    }
    static T FindChild<T>(Transform root,string name)where T:Component=>root.GetComponentsInChildren<T>(true).FirstOrDefault(x=>x.name==name);
    static void Bind(SerializedObject o,string field,UnityEngine.Object value)=>o.FindProperty(field).objectReferenceValue=value;
    static RectTransform Rect(string name,Transform parent){var o=new GameObject(name,typeof(RectTransform));o.layer=5;o.transform.SetParent(parent,false);return o.GetComponent<RectTransform>();}
    static Image Panel(string name,Transform parent,Color color){var r=Rect(name,parent);var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;}
    static TMP_Text Text(string name,Transform parent,string text,int size,Color color){var r=Rect(name,parent);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
    static void Place(RectTransform r,float ax,float ay,float bx,float by,float left,float bottom,float right,float top){r.anchorMin=new Vector2(ax,ay);r.anchorMax=new Vector2(bx,by);r.offsetMin=new Vector2(left,bottom);r.offsetMax=new Vector2(right,top);r.localScale=Vector3.one;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
}
