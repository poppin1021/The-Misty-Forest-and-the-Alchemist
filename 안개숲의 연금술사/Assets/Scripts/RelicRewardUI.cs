using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RelicRewardUI : MonoBehaviour
{
    [Serializable]public class Card{public GameObject root;public Image icon;public TMP_Text nameText,description;public Button button;}
    public RelicVisualLibrary library;
    public ForestExplorationUI owner;
    public Card[] cards;
    void Awake(){for(int i=0;i<cards.Length;i++){int index=i;cards[i].button.onClick.AddListener(()=>owner.Act(index));}}
    public void Show(string[] ids)
    {
        gameObject.SetActive(true);
        for(int i=0;i<cards.Length;i++)
        {
            bool visible=ids!=null&&i<ids.Length;cards[i].root.SetActive(visible);if(!visible)continue;
            var relic=RelicCatalog.Find(ids[i]);cards[i].icon.sprite=library.Get(ids[i]);
            cards[i].nameText.text=relic?.name??ids[i];cards[i].description.text=relic?.description??"";
        }
    }
    public void Hide(){gameObject.SetActive(false);}
}
