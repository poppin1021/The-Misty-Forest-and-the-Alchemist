using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 원화와 연결은 씬에 저장한다. Canvas의 EnemyImage에서 Sprite 목록을 수정할 수 있다.
public static class ForestEnemyArtInstaller
{
    public static readonly string[] Ids = { "roe", "fox", "bear", "stag", "tiger" };
    public static readonly string[] Paths = {
        "Assets/Art/Enemies/CorruptedRoe.png", "Assets/Art/Enemies/CorruptedFox.png",
        "Assets/Art/Enemies/CorruptedBear.png", "Assets/Art/Enemies/CorruptedStag.png",
        "Assets/Art/Enemies/CorruptedTiger.png"
    };
    [MenuItem("Tools/안개숲/몬스터 원화 5종 적용")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("재생을 중지해주세요.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ImportSprites(); ConnectBattle(); AssetDatabase.SaveAssets();
        Debug.Log("PASS ENEMY ART INSTALL: roe, fox, bear, stag, tiger and tutorial boar connected; wolf and owl excluded");
    }
    public static void ImportSprites()
    {
        AssetDatabase.Refresh();
        foreach (string path in Paths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("원화를 찾지 못했습니다: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = path.EndsWith("/CorruptedTiger.png", StringComparison.Ordinal) ? 1024 : 512;
            importer.spritePixelsPerUnit = 100;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(.5f, .5f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null) throw new InvalidOperationException("Sprite 임포트 실패: " + path);
        }
    }
    public static void ConnectBattle()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle = UnityEngine.Object.FindAnyObjectByType<BagController>();
        if (battle == null) throw new InvalidOperationException("BagController를 찾지 못했습니다.");
        var target = (RectTransform)new SerializedObject(battle).FindProperty("enemyTarget").objectReferenceValue;
        var image = target.GetComponent<Image>();
        var view = target.GetComponent<ForestEnemySpriteUI>() ?? target.gameObject.AddComponent<ForestEnemySpriteUI>();
        var serial = new SerializedObject(view); var entries = serial.FindProperty("monsterSprites");
        var boar = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Enemies/Enemies.png").OfType<Sprite>().First();
        entries.arraySize = Ids.Length + 1;
        for (int i = 0; i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("id").stringValue = i == 0 ? "boar" : Ids[i-1];
            entry.FindPropertyRelative("sprite").objectReferenceValue = i == 0 ? boar : AssetDatabase.LoadAssetAtPath<Sprite>(Paths[i-1]);
            entry.FindPropertyRelative("size").vector2Value = i > 0 && Ids[i-1] == "tiger" ? new Vector2(760f, 420f) : Vector2.zero;
        }
        var preview = serial.FindProperty("previewId");
        preview.stringValue = ForestEnemyCatalog.ActiveId(preview.stringValue);
        serial.ApplyModifiedPropertiesWithoutUndo();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Paths[0]);
        image.preserveAspect = true; image.color = Color.white;
        view.ApplyId("roe");
        EditorUtility.SetDirty(view); EditorUtility.SetDirty(image);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
}
