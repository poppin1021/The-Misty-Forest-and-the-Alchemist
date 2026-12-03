using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TeaBrewingUI : MonoBehaviour
{
    [Serializable]public class Row{public string ingredient;public Image icon;public TMP_Text nameText,effect;public Button button;}
    public ForestExplorationUI owner;
    public GameObject panel;
    public Button closeButton;
    public Row[] rows;
    void Awake()
    {
        closeButton.onClick.AddListener(Close);
        foreach(var row in rows){string ingredient=row.ingredient;row.button.onClick.AddListener(()=>owner.BrewTea(ingredient));}
        panel.SetActive(false);
    }
    public void Open()
    {
        var data=GameSession.CurrentSave;
        foreach(var row in rows)
        {
            int count=(data.bagTokens??new string[0]).Count(n=>IngredientCatalog.Normalize(n)==row.ingredient);
            row.nameText.text=IngredientCatalog.DisplayName(row.ingredient)+" × "+count;
            row.button.interactable=TeaBrewing.CanBrew(data,row.ingredient,out string reason);
            row.effect.text=TeaBrewing.Effect(row.ingredient)+(row.button.interactable?"":"\n"+reason);
        }
        panel.transform.SetAsLastSibling();panel.SetActive(true);
    }
    public void Close(){panel.SetActive(false);}
}
