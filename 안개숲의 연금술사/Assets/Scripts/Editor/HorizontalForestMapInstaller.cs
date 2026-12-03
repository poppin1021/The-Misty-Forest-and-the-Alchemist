using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class HorizontalForestMapInstaller
{
    const string NodePath="Assets/Prefabs/ForestMapNode.prefab";
    const string LinkPath="Assets/Prefabs/ForestMapLink.prefab";
    static TMP_FontAsset font;
    static readonly Color Ink=new Color32(64,58,45,255);
    [MenuItem("Tools/안개숲/도형 가로 지도와 8단계 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/NanumGothic-Regular SDF.asset");
        Prefabs();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Exploration.unity");
        var ui=UnityEngine.Object.FindAnyObjectByType<ForestExplorationUI>();var data=new SerializedObject(ui);
        foreach(var image in UnityEngine.Object.FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(i=>i.name=="ForestBackground"||i.name=="ForestShade"))
        {image.sprite=null;image.color=image.name=="ForestBackground"?new Color32(29,43,44,255):new Color(0,0,0,0);image.raycastTarget=false;}
        var paths=(GameObject)data.FindProperty("pathsRoot").objectReferenceValue;
        if(data.FindProperty("routeMap").objectReferenceValue==null)
        {
            foreach(Transform child in paths.transform)child.gameObject.SetActive(false);
            Place(paths.transform as RectTransform,0,0,1,1,70,110,-70,-210);
            var map=Build(paths.transform);Bind(ui,"routeMap",map);
        }
        data.Update();
        var description=(TMP_Text)data.FindProperty("descriptionText").objectReferenceValue;description.transform.parent.gameObject.SetActive(false);
        var markers=data.FindProperty("roundMarkers");
        for(int i=0;i<markers.arraySize;i++)((TMP_Text)markers.GetArrayElementAtIndex(i).objectReferenceValue).gameObject.SetActive(false);
        markers.arraySize=0;data.ApplyModifiedPropertiesWithoutUndo();
        var record=(TMP_Text)data.FindProperty("journalText").objectReferenceValue;record.gameObject.SetActive(false);
        foreach(var old in record.transform.parent.GetComponentsInChildren<ForestMapUI>(true))old.gameObject.SetActive(false);
        if(data.FindProperty("journalGraph").objectReferenceValue==null)
        {
            var map=Build(record.transform.parent);Place(map.transform as RectTransform,0,0,1,1,18,18,-18,-100);Bind(ui,"journalGraph",map);
        }
        Theme(ui.transform);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var hud=UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();var h=new SerializedObject(hud);
        var page=(RectTransform)h.FindProperty("mapPage").objectReferenceValue;
        foreach(var old in page.GetComponentsInChildren<ForestMapUI>(true))old.gameObject.SetActive(false);
        if(h.FindProperty("routeMap").objectReferenceValue==null)Bind(hud,"routeMap",Build(page));
        Theme(page);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("PASS HORIZONTAL MAP INSTALL: primitive maps in both scenes, editable node/link prefabs and paper reveal connected");
    }
    static void Prefabs()
    {
        if(AssetDatabase.LoadAssetAtPath<GameObject>(NodePath)==null)
        {
            var root=Rect("ForestMapNode",null);At(root,0,0,76,76);
            var graphic=root.gameObject.AddComponent<ForestMapNodeGraphic>();graphic.raycastTarget=true;
            var button=root.gameObject.AddComponent<Button>();button.targetGraphic=graphic;button.transition=Selectable.Transition.None;
            var kind=Text("KindLabel",root,"전투",22);Stretch(kind.rectTransform,1,15,-1,-15);
            var state=Text("StateLabel",root,"이동 가능",17);At(state.rectTransform,0,-55,130,28);
            var node=root.gameObject.AddComponent<ForestMapNodeView>();Bind(node,"shape",graphic);Bind(node,"kindLabel",kind);Bind(node,"stateLabel",state);Bind(node,"button",button);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject,NodePath);UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
        if(AssetDatabase.LoadAssetAtPath<GameObject>(LinkPath)==null)
        {
            var line=Panel("ForestMapLink",null,new Color32(169,153,117,180));At(line.rectTransform,0,0,200,3);line.raycastTarget=false;
            PrefabUtility.SaveAsPrefabAsset(line.gameObject,LinkPath);UnityEngine.Object.DestroyImmediate(line.gameObject);
        }
    }
    static HorizontalForestMapUI Build(Transform parent)
    {
        var root=Rect("HorizontalForestMap",parent);Stretch(root);
        var map=root.gameObject.AddComponent<HorizontalForestMapUI>();
        var window=Rect("PaperViewport",root);At(window,0,0,1500,600);window.gameObject.AddComponent<RectMask2D>();
        var sheet=Rect("SheetContents",window);At(sheet,0,0,1500,600);
        var paper=Panel("PlainPaper",sheet,new Color32(237,217,170,255));Stretch(paper.rectTransform);paper.raycastTarget=false;
        var top=Panel("TopRule",sheet,new Color32(188,162,113,255));Place(top.rectTransform,0,1,1,1,15,-5,-15,-3);top.raycastTarget=false;
        var bottom=Panel("BottomRule",sheet,new Color32(188,162,113,255));Place(bottom.rectTransform,0,0,1,0,15,3,-15,5);bottom.raycastTarget=false;
        var content=Rect("MapInk",sheet);Stretch(content);var ink=content.gameObject.AddComponent<CanvasGroup>();
        var lines=Rect("GeneratedLinks",content);Stretch(lines);
        var nodes=Rect("GeneratedNodes",content);Stretch(nodes);
        var entry=Panel("Entrance",content,new Color32(109,91,59,255));At(entry.rectTransform,-725,0,12,12);entry.raycastTarget=false;
        var entryLabel=Text("EntranceLabel",entry.transform,"입구",16);At(entryLabel.rectTransform,0,-24,60,25);
        var headers=new TMP_Text[8];
        for(int i=0;i<8;i++){headers[i]=Text("Stage"+(i+1),content,(i+1)+"단계",24);At(headers[i].rectTransform,-615+i*175,272,130,35);}
        var left=Roll("LeftRoll",root);var right=Roll("RightRoll",root);At(left,-760,0,32,630);At(right,760,0,32,630);
        var detail=Text("MapDetails",root,"초록색 노드 선택 · 금색 현재 위치 · 연결된 길로만 이동할 수 있습니다.",22);detail.color=new Color32(239,234,219,255);Place(detail.rectTransform,0,0,1,0,25,-32,-25,40);
        var preview=Rect("EditorPreview",nodes);Stretch(preview);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(NodePath).GetComponent<ForestMapNodeView>();
        for(int i=0;i<8;i++)
        {
            var n=((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject,preview)).GetComponent<ForestMapNodeView>();
            n.name="PreviewStage"+(i+1);At(n.transform as RectTransform,-615+i*175,0,76,76);
            n.Bind(null,new ForestPath{round=i+1,kind=i==3||i==6?ForestNodeKind.Rest:i==7?ForestNodeKind.Boss:ForestNodeKind.Battle},i==0,false,false,false);
        }
        Bind(map,"paperWindow",window);Bind(map,"sheet",sheet);Bind(map,"leftRoll",left);Bind(map,"rightRoll",right);Bind(map,"ink",ink);
        Bind(map,"nodeLayer",nodes);Bind(map,"lineLayer",lines);Bind(map,"entrance",entry.rectTransform);Bind(map,"detailText",detail);Bind(map,"editorPreview",preview.gameObject);
        Bind(map,"nodePrefab",prefab);Bind(map,"linePrefab",AssetDatabase.LoadAssetAtPath<GameObject>(LinkPath).GetComponent<Image>());
        var so=new SerializedObject(map);var array=so.FindProperty("columnLabels");array.arraySize=8;
        for(int i=0;i<8;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=headers[i];so.ApplyModifiedPropertiesWithoutUndo();
        return map;
    }
    static RectTransform Roll(string name,Transform parent)
    {
        var image=Panel(name,parent,new Color32(146,105,65,255));image.raycastTarget=false;
        var top=Panel("TopCap",image.transform,new Color32(110,76,47,255));At(top.rectTransform,0,0,48,20);top.rectTransform.anchorMin=top.rectTransform.anchorMax=new Vector2(.5f,1);top.raycastTarget=false;
        var bottom=Panel("BottomCap",image.transform,new Color32(110,76,47,255));At(bottom.rectTransform,0,0,48,20);bottom.rectTransform.anchorMin=bottom.rectTransform.anchorMax=new Vector2(.5f,0);bottom.raycastTarget=false;
        return image.rectTransform;
    }
    static void Theme(Transform root)
    {
        foreach(var map in root.GetComponentsInChildren<HorizontalForestMapUI>(true))
        {var data=new SerializedObject(map);var text=(TMP_Text)data.FindProperty("detailText").objectReferenceValue;text.color=new Color32(239,234,219,255);EditorUtility.SetDirty(text);}
    }
    static TMP_Text Text(string name,Transform parent,string value,float size)
    {var t=Rect(name,parent).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=value;t.fontSize=size;t.color=Ink;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;}
    static Image Panel(string name,Transform parent,Color tint){var image=Rect(name,parent).gameObject.AddComponent<Image>();image.color=tint;return image;}
    static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.layer=5;if(parent!=null)go.transform.SetParent(parent,false);return go.transform as RectTransform;}
    static void At(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
    static void Stretch(RectTransform r,float l=0,float b=0,float rr=0,float t=0){Place(r,0,0,1,1,l,b,rr,t);}
    static void Place(RectTransform r,float minX,float minY,float maxX,float maxY,float l,float b,float rr,float t){r.anchorMin=new Vector2(minX,minY);r.anchorMax=new Vector2(maxX,maxY);r.offsetMin=new Vector2(l,b);r.offsetMax=new Vector2(rr,t);}
    static void Bind(UnityEngine.Object owner,string field,UnityEngine.Object value){var data=new SerializedObject(owner);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
}
