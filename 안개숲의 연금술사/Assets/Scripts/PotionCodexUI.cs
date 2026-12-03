using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 항목은 씬에 미리 저장한다. 코드에서는 선택한 탭의 내용과 이미지만 갱신한다.
public class PotionCodexUI:MonoBehaviour
{
    [Serializable]public class Slot{public string[] ingredients;public GalleryEntryUI entry;}
    public Slot[] slots;
    public ScrollRect scroll;
    public TMP_Text hint;
    public void Show(bool withAdditives,BagController battle)
    {
        foreach(var slot in slots){
            var list=new List<string>(slot.ingredients);bool additive=list.Any(IngredientCatalog.IsAdditive);
            slot.entry.gameObject.SetActive(additive==withAdditives);if(additive!=withAdditives)continue;
            var potion=PotionRecipes.Create(list);if(potion==null){slot.entry.gameObject.SetActive(false);continue;}
            string recipe=string.Join("\n",list.GroupBy(IngredientCatalog.Normalize).Select(g=>IngredientCatalog.DisplayName(g.Key)+" × "+g.Count()));
            slot.entry.Bind(battle.GetPotionArtwork(list),potion.potionName,withAdditives?"첨가제 물약":"기본 물약","필요 재료\n"+recipe+"\n\n"+PotionEffects.Describe(potion));
        }
        if(hint!=null)hint.text="물약에 마우스를 올리면 필요한 재료와 효과를 볼 수 있습니다.";
        scroll.StopMovement();Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);scroll.verticalNormalizedPosition=1f;
    }
}
