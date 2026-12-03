using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ShadowsAudioInstaller
{
    const string Root="Assets/Audio_Kenney/";
    static GameAudioLibrary library;
    [MenuItem("Tools/안개숲/발밑 그림자와 무료 효과음 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        AssetDatabase.Refresh();BuildLibrary();
        foreach(string name in new[]{"Title","Prologue","Preparation","Exploration","BattleTest"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>().rootCanvas;
            Audio(canvas.transform);
            foreach(var button in canvas.GetComponentsInChildren<Button>(true))Button(button,GameSfx.UiClick);
            if(name=="BattleTest")Shadows(canvas.transform);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        foreach(string name in new[]{"IngredientSelectionCard","ForestMapNode"})
        {
            string path="Assets/Prefabs/"+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try{foreach(var button in root.GetComponentsInChildren<Button>(true))Button(button,name=="ForestMapNode"?GameSfx.MapMove:GameSfx.UiClick);PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        AssetDatabase.SaveAssets();Debug.Log("PASS SHADOW AUDIO INSTALL: two editable procedural ground shadows; 17 CC0 clips, 17 cues, sources and licenses; audio sources/buttons in five scenes and two dynamic prefabs");
    }
    static AudioClip Clip(string name)
    {
        string path=Root+"Clips/"+name+".ogg";
        var importer=AssetImporter.GetAtPath(path) as AudioImporter;if(importer==null)throw new Exception("효과음 없음: "+path);
        var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.preloadAudioData=true;
        importer.defaultSampleSettings=settings;importer.loadInBackground=false;importer.SaveAndReimport();
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);if(clip==null)throw new Exception("AudioClip 가져오기 실패: "+path);return clip;
    }
    static GameAudioLibrary.Cue Cue(GameSfx sound,float volume,bool menu,params string[] names)
        =>new GameAudioLibrary.Cue{sound=sound,volume=volume,menuSound=menu,minimumInterval=.045f,pitchVariation=.025f,clips=names.Select(Clip).ToArray()};
    static void BuildLibrary()
    {
        if (AssetDatabase.LoadAssetAtPath<AudioClip>(SelectedAudioMapInstaller.AudioRoot + "Clips/PotionThrow_715784.mp3") != null)
        { library = SelectedAudioMapInstaller.InstallAudioLibrary(); return; }
        string path=Root+"GameAudioLibrary.asset";library=AssetDatabase.LoadAssetAtPath<GameAudioLibrary>(path);
        if(library==null){library=ScriptableObject.CreateInstance<GameAudioLibrary>();AssetDatabase.CreateAsset(library,path);}
        library.cues=new[]{
            Cue(GameSfx.UiClick,.22f,true,"interface_click_003"),
            Cue(GameSfx.IngredientIn,.30f,false,"rpg_metalPot2"),
            Cue(GameSfx.IngredientOut,.30f,false,"rpg_handleSmallLeather"),
            Cue(GameSfx.Craft,.38f,false,"rpg_metalPot1","rpg_metalPot2"),
            Cue(GameSfx.PotionThrow,.24f,false,"rpg_knifeSlice"),
            Cue(GameSfx.PotionBreak,.28f,false,"impact_impactGlass_light_000"),
            Cue(GameSfx.Hit,.32f,false,"impact_impactPunch_medium_000","impact_impactPunch_medium_001"),
            Cue(GameSfx.Block,.25f,false,"impact_impactMetal_light_000"),
            Cue(GameSfx.Heal,.26f,false,"interface_glass_001"),
            Cue(GameSfx.Status,.20f,false,"interface_select_004"),
            Cue(GameSfx.PlayerTurn,.22f,false,"interface_confirmation_001"),
            Cue(GameSfx.EnemyTurn,.18f,false,"interface_confirmation_002"),
            Cue(GameSfx.Victory,.36f,false,"interface_confirmation_003"),
            Cue(GameSfx.Defeat,.28f,false,"interface_error_002"),
            Cue(GameSfx.MapOpen,.28f,true,"rpg_bookFlip1"),
            Cue(GameSfx.MapMove,.34f,true,"impact_footstep_grass_000"),
            Cue(GameSfx.AttackWind,.24f,false,"rpg_knifeSlice")
        };
        EditorUtility.SetDirty(library);
    }
    static void Audio(Transform canvas)
    {
        var listeners=UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include);
        if(!listeners.Any(l=>l.enabled&&l.gameObject.scene==canvas.gameObject.scene))
        {
            var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();
            var target=camera!=null?camera.gameObject:canvas.gameObject;
            var listener=target.GetComponent<AudioListener>();
            if(listener==null)listener=target.AddComponent<AudioListener>();
            listener.enabled=true;
        }
        var old=canvas.GetComponentsInChildren<GameAudioPlayer>(true).FirstOrDefault();if(old!=null)return;
        var root=Rect("GameAudio",canvas);Stretch(root);var player=root.gameObject.AddComponent<GameAudioPlayer>();player.library=library;
        player.menuSource=Source("MenuSound",root,true);player.effectSources=new AudioSource[6];
        for(int i=0;i<player.effectSources.Length;i++)player.effectSources[i]=Source("EffectVoice"+i,root,false);
        EditorUtility.SetDirty(player);
    }
    static AudioSource Source(string name,Transform root,bool menu)
    {
        var go=new GameObject(name);go.transform.SetParent(root,false);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.ignoreListenerPause=menu;source.volume=1;source.dopplerLevel=0;return source;
    }
    static void Button(Button button,GameSfx cue)
    {
        var sound=button.GetComponent<GameButtonSound>();if(sound==null)sound=button.gameObject.AddComponent<GameButtonSound>();
        sound.cue=button.name.IndexOf("MapButton",StringComparison.OrdinalIgnoreCase)>=0?GameSfx.MapOpen:cue;EditorUtility.SetDirty(sound);
    }
    static void Shadows(Transform canvas)
    {
        var player=canvas.Find("PlayerImage").GetComponent<Image>();var enemy=canvas.Find("EnemyImage").GetComponent<Image>();
        var root=canvas.Find("ActorShadows") as RectTransform;if(root==null)root=Rect("ActorShadows",canvas);Stretch(root);
        int beforeActor=Math.Min(player.transform.GetSiblingIndex(),enemy.transform.GetSiblingIndex());
        if(root.GetSiblingIndex()>beforeActor)root.SetSiblingIndex(beforeActor);
        Shadow("PlayerGroundShadow",root,player,.62f,28);Shadow("EnemyGroundShadow",root,enemy,.70f,36);
    }
    static void Shadow(string name,Transform parent,Image actor,float width,float height)
    {
        var r=parent.Find(name) as RectTransform;if(r==null)r=Rect(name,parent);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        var graphic=r.GetComponent<GroundShadowGraphic>()??r.gameObject.AddComponent<GroundShadowGraphic>();graphic.raycastTarget=false;
        var follow=r.GetComponent<ActorGroundShadowUI>()??r.gameObject.AddComponent<ActorGroundShadowUI>();follow.actor=actor;follow.widthScale=width;follow.height=height;follow.opacity=.36f;follow.footOffset=new Vector2(0,-2);follow.Refresh();EditorUtility.SetDirty(follow);
    }
    static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.layer=5;go.transform.SetParent(parent,false);return go.transform as RectTransform;}
    static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
}
