using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AltarOfferingUI:MonoBehaviour
{
    public ForestExplorationUI owner;
    public GameObject panel;
    public Button closeButton;
    public TeaBrewingUI.Row[] rows;
    public bool IsOpen=>panel!=null&&panel.activeSelf;
    void Awake(){closeButton.onClick.AddListener(Close);foreach(var row in rows){string item=row.ingredient;row.button.onClick.AddListener(()=>Select(item));}panel.SetActive(false);}
    public void Open(){
        var d=GameSession.CurrentSave;
        foreach(var row in rows){int n=(d.bagTokens??new string[0]).Count(x=>IngredientCatalog.Normalize(x)==row.ingredient);row.nameText.text=IngredientCatalog.DisplayName(row.ingredient)+" × "+n;
            row.button.interactable=AltarOfferings.CanOffer(d,row.ingredient,out var reason);row.effect.text=AltarOfferings.RewardText(row.ingredient)+(row.button.interactable?"":"\n"+reason);}
        panel.transform.SetAsLastSibling();panel.SetActive(true);
    }
    void Select(string ingredient){var next=ForestJourney.Copy(GameSession.CurrentSave);if(!AltarOfferings.Offer(next,ingredient))return;if(ForestJourney.Commit(next,out _)){Close();owner.Refresh();}}
    public void Close(){panel.SetActive(false);}
}
