using System;
using UnityEngine;
using UnityEngine.UI;

// Canvas의 EnemyImage에 붙인다. 아래 목록의 Sprite를 원화로 교체할 수 있다.
[RequireComponent(typeof(Image))]
public class ForestEnemySpriteUI : MonoBehaviour
{
    [Serializable]
    public class Entry { public string id; public Sprite sprite; }
    [SerializeField] private Entry[] monsterSprites;
    [SerializeField] private bool alignFeet = true;
    [Header("BattleTest 씬을 직접 재생할 때")]
    [SerializeField] private bool randomizePreview = true;
    [SerializeField] private string previewId = "roe";
    public string CurrentId { get; private set; }

    public void Apply(GameSaveData data)
    {
        string id;
        if (TutorialFlow.IsBattle(data)) id = "boar";
        else if (ForestJourney.IsActiveBattle(data))
        {
            ForestEnemyCatalog.Assign(data.forestRun.activePath, data.forestRun.seed);
            id = data.forestRun.activePath.enemyId;
        }
        else id = randomizePreview ? ForestEnemyCatalog.NormalIds[UnityEngine.Random.Range(0, ForestEnemyCatalog.NormalIds.Length)] : previewId;
        ApplyId(id);
    }
    public void ApplyId(string id)
    {
        id = ForestEnemyCatalog.ActiveId(id);
        var entry = Array.Find(monsterSprites ?? new Entry[0], e => e != null && e.id == id);
        if (entry == null || entry.sprite == null) { Debug.LogWarning("적 이미지 연결을 확인해주세요: " + id, this); return; }
        CurrentId = id;
        var image = GetComponent<Image>(); image.sprite = entry.sprite;
        image.color = Color.white; image.preserveAspect = true;
        if (alignFeet)
        {
            var rect = image.rectTransform;
            var pivot = new Vector2(rect.pivot.x, 0f);
            var shift = Vector2.Scale(pivot - rect.pivot, rect.rect.size);
            rect.pivot = pivot; rect.anchoredPosition += shift;
        }
    }
}
