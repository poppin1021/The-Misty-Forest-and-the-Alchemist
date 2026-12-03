using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class RemainingBagUI:MonoBehaviour
{
    [Serializable]public class Slot{public string ingredient;public GalleryEntryUI entry;}
    public Slot[] slots;
    public TMP_Text summary,emptyMessage;
    public void Refresh(IReadOnlyList<string> remaining,Func<string,Sprite> getSprite)
    {
        var counts=remaining.GroupBy(IngredientCatalog.Normalize).ToDictionary(g=>g.Key,g=>g.Count());
        foreach(var slot in slots){
            counts.TryGetValue(IngredientCatalog.Normalize(slot.ingredient),out int count);slot.entry.gameObject.SetActive(count>0);
            if(count>0)slot.entry.Bind(getSprite(slot.ingredient),IngredientCatalog.DisplayName(slot.ingredient),"가방에 남은 재료",IngredientCatalog.Description(slot.ingredient),count);
        }
        summary.text="가방에 남은 재료 "+remaining.Count+"개";emptyMessage.gameObject.SetActive(remaining.Count==0);
    }
}
