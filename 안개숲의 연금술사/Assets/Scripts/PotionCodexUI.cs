using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PotionCodexUI:MonoBehaviour
{
    [Serializable]public class Slot{public string[] ingredients;public GalleryEntryUI entry;}
    public Slot[] slots;public ScrollRect scroll;public TMP_Text hint;
    public void Show(bool unused,BagController battle)
    {
        foreach(var slot in slots){
            var list=new List<string>(slot.ingredients);var potion=PotionRecipes.Create(list);
            slot.entry.gameObject.SetActive(potion!=null);if(potion==null)continue;
            string recipe=string.Join("\n",list.GroupBy(IngredientCatalog.Normalize).Select(g=>IngredientCatalog.DisplayName(g.Key)+" × "+g.Count()));
            slot.entry.Bind(battle!=null?battle.GetPotionArtwork(list):slot.entry.icon.sprite,potion.potionName,"물약","필요 재료\n"+recipe+"\n\n"+PotionEffects.Describe(potion));
        }
        if(hint!=null)hint.text="물약에 마우스를 올리면 필요한 재료와 효과를 볼 수 있습니다.";
        scroll.StopMovement();Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);scroll.verticalNormalizedPosition=1f;
    }
}
