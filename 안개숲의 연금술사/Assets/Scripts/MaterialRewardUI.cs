using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 카드와 그림은 Canvas에 저장한다. 표시와 실제 지급 수량은 같은 규칙을 사용한다.
public class MaterialRewardUI : MonoBehaviour
{
    [Serializable] public class Card
    { public GameObject root; public Image icon; public TMP_Text nameText,quantity; public Button button; public UIHoverHint hint; }
    public ForestExplorationUI owner;
    public Sprite[] ingredients;
    public Card[] cards;
    void Awake()
    { for(int i=0;i<cards.Length;i++){int index=i;cards[i].button.onClick.AddListener(()=>owner.Act(index));} }
    public void Show(string[] offers)
    {
        gameObject.SetActive(true);
        for(int i=0;i<cards.Length;i++)
        {
            bool visible=offers!=null&&i<offers.Length&&!string.IsNullOrEmpty(offers[i]);
            var card=cards[i];card.root.SetActive(visible);if(!visible)continue;
            string id=IngredientCatalog.Normalize(offers[i]);int index=Array.IndexOf(IngredientCatalog.AllIngredients,id);
            card.icon.sprite=index>=0&&index<ingredients.Length?ingredients[index]:null;
            card.icon.enabled=card.icon.sprite!=null;
            card.nameText.text=IngredientCatalog.DisplayName(id);
            card.quantity.text="× "+ForestJourney.RewardAmount(id)+"  ·  선택하여 받기";
            if(card.hint!=null){card.hint.title=card.nameText.text;card.hint.category="재료 보상";card.hint.description=IngredientCatalog.Description(id);}
        }
    }
    public void Hide(){gameObject.SetActive(false);}
}
