using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 기존 원화와 Canvas 항목을 유지하면서 45개 조합의 연결만 갱신한다.
public static class NineIngredientsInstaller
{
    static T Ref<T>(UnityEngine.Object o,string field)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(field).objectReferenceValue;
    [MenuItem("Tools/안개숲/재료 9종과 45가지 조합 연결")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("재생을 중지해주세요.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        string previous=SceneManager.GetActiveScene().path;
        UpdateArtwork();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        var battle=UnityEngine.Object.FindAnyObjectByType<BagController>();
        var hud=UnityEngine.Object.FindAnyObjectByType<BattleHudUI>();
        var gallery=Ref<PotionCodexUI>(hud,"potionGallery");
        var pairs=PotionRecipes.AllPairs();var old=gallery.slots;
        if(old==null||old.Length<45)throw new InvalidOperationException("기존 도감 카드 연결을 확인해주세요.");
        var slots=new List<PotionCodexUI.Slot>();
        for(int i=0;i<pairs.Count;i++)
        {
            var entry=old[i].entry;var potion=PotionRecipes.Create(pairs[i]);
            entry.gameObject.name="Potion_"+potion.potionName;entry.gameObject.SetActive(true);
            entry.Bind(battle.GetPotionArtwork(pairs[i]),potion.potionName,"물약",PotionEffects.Describe(potion));
            slots.Add(new PotionCodexUI.Slot{ingredients=pairs[i].ToArray(),entry=entry});
        }
        foreach(var slot in old.Skip(45))if(slot?.entry!=null)UnityEngine.Object.DestroyImmediate(slot.entry.gameObject);
        gallery.slots=slots.ToArray();
        var basic=Ref<TMP_Text>(hud,"basicTab");var additive=Ref<TMP_Text>(hud,"additiveTab");
        additive.GetComponentInParent<Button>(true).gameObject.SetActive(false);basic.text="물약 45종";
        LayoutRebuilder.ForceRebuildLayoutImmediate(gallery.scroll.content);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Preparation.unity");
        foreach(var d in UnityEngine.Object.FindObjectsByType<TutorialDirector>(FindObjectsSortMode.None))
        {
            var so=new SerializedObject(d);var pages=so.FindProperty("shopPages");var page=pages.GetArrayElementAtIndex(6);
            page.FindPropertyRelative("title").stringValue="재료 두 개로 조합";
            page.FindPropertyRelative("description").stringValue="재료는 모두 두 개씩 조합합니다. 같은 재료 두 개도 함께 넣을 수 있습니다.";
            page.FindPropertyRelative("action").stringValue="지금은 홍등열매와 갑각잎 조합부터 익혀도 충분합니다.";
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Debug.Log("PASS NINE INGREDIENT INSTALL: 45 editable codex cards, all recipe artwork, single category, tutorial updated");
    }
    public static void UpdateArtwork()
    {
        var library=AssetDatabase.LoadAssetAtPath<PotionVisualLibrary>("Assets/Art/Potion/PotionVisualLibrary.asset");
        if(library==null)throw new InvalidOperationException("물약 이미지 목록을 확인해주세요.");
        var old=library.entries??new PotionVisualLibrary.Entry[0];var entries=new List<PotionVisualLibrary.Entry>();
        Func<string,int,Sprite> part=(atlas,i)=>AssetDatabase.LoadAllAssetsAtPath("Assets/Art/UI/"+atlas+".png").OfType<Sprite>().First(s=>s.name==atlas+"_"+i);
        foreach(var pair in PotionRecipes.AllPairs())
        {
            var p=PotionRecipes.Create(pair);var existing=Array.Find(old,e=>e!=null&&e.potionName==p.potionName&&e.sprite!=null);
            Sprite sprite=existing?.sprite;
            if(sprite==null)
            {
                if(p.damage>0||p.piercingDamage>0)sprite=part("POTION",0);
                else if(p.block>0)sprite=part("POTION",4);
                else if(p.healing>0)sprite=part("POTION",7);
                else if(p.drawCount>0)sprite=part("POTION",9);
                else if(p.weakTurns>0)sprite=part("POTION2",0);
                else if(p.vulnerableTurns>0)sprite=part("POTION2",1);
                else if(PotionEffects.HasPoison(p))sprite=part("POTION2",2);
                else sprite=part("POTION2",3);
            }
            entries.Add(new PotionVisualLibrary.Entry{potionName=p.potionName,sprite=sprite});
        }
        library.entries=entries.ToArray();EditorUtility.SetDirty(library);
    }
}
