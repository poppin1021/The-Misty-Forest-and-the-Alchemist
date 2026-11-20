using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 결과창에 연출용 CanvasGroup을 저장하고 기존 창을 연결한다.
public static class BattleResultPresentationInstaller
{
    [MenuItem("Tools/안개숲/전투 종료 연출 연결")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("재생을 중지한 뒤 실행해주세요.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/BattleTest.unity")
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene("Assets/Scenes/BattleTest.unity");
        }
        BattleResultController result = UnityEngine.Object.FindAnyObjectByType<BattleResultController>();
        if (result == null) throw new InvalidOperationException("BattleResultController를 찾지 못했습니다.");
        SerializedObject data = new SerializedObject(result);
        GameObject panel = data.FindProperty("resultPanel").objectReferenceValue as GameObject;
        TMP_Text title = data.FindProperty("resultTitleText").objectReferenceValue as TMP_Text;
        RectTransform window = title.transform.parent as RectTransform;
        CanvasGroup backdrop = panel.GetComponent<CanvasGroup>();
        if (backdrop == null) backdrop = panel.AddComponent<CanvasGroup>();
        CanvasGroup foreground = window.GetComponent<CanvasGroup>();
        if (foreground == null) foreground = window.gameObject.AddComponent<CanvasGroup>();
        data.FindProperty("resultWindow").objectReferenceValue = window;
        data.FindProperty("resultVisibility").objectReferenceValue = backdrop;
        data.FindProperty("windowVisibility").objectReferenceValue = foreground;
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("씬 저장에 실패했습니다.");
        Debug.Log("PASS RESULT INSTALL: saved result-window Canvas groups and presentation settings");
        Selection.activeGameObject = result.gameObject;
    }
}
