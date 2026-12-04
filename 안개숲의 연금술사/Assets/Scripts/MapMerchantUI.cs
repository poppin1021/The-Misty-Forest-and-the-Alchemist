using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 슬롯과 배경은 Exploration/Canvas에 저장한다. 실행 시에는 내용과 구매 가능 여부만 갱신한다.
public class MapMerchantUI:MonoBehaviour
{
    [Serializable]public class Slot{public GameObject root;public Image icon;public TMP_Text name,price,stock,label;public Button buy;public UIHoverHint hint;}
    public Slot[] slots;
    public TMP_Text coins;
    public Button leave;
    public RelicVisualLibrary relicLibrary;
    public Sprite[] ingredients;
    public bool coinPriceIcon;
    private ForestExplorationUI owner;
    void Awake(){for(int i=0;i<slots.Length;i++){int index=i;slots[i].buy.onClick.AddListener(()=>owner?.Act(index));}leave.onClick.AddListener(()=>owner?.Continue());}
    public void Hide(){gameObject.SetActive(false);}
    public void Show(ForestExplorationUI controller,GameSaveData data)
    {
        owner=controller;ForestMerchant.Prepare(data);gameObject.SetActive(true);coins.text=data.coins.ToString();
        var r=data.forestRun;
        for(int i=0;i<slots.Length;i++){
            var slot=slots[i];string id=i<r.offers.Length?r.offers[i]:null;bool valid=!string.IsNullOrEmpty(id);
            slot.root.SetActive(true);slot.buy.interactable=valid&&!r.bought[i]&&data.coins>=ForestMerchant.Price(data,i)&&(i<3||!RelicCatalog.Has(r,id));
            var relic=i>=3?RelicCatalog.Find(id):null;
            slot.name.text=valid?(relic?.name??IngredientCatalog.DisplayName(id)):"판매 가능한 유물 없음";
            slot.price.text=valid?ForestMerchant.Price(data,i)+(coinPriceIcon?"":" 코인"):"—";
            slot.stock.text=valid?(r.bought[i]?"품절":"재고 1"):"";slot.label.text=valid&&r.bought[i]?"품절":"구매";
            int ingredientIndex=Array.IndexOf(IngredientCatalog.AllIngredients,id);
            slot.icon.sprite=i>=3?relicLibrary.Get(id):ingredientIndex>=0&&ingredientIndex<ingredients.Length?ingredients[ingredientIndex]:null;
            slot.icon.enabled=slot.icon.sprite!=null;slot.icon.color=r.bought[i]?new Color(1,1,1,.3f):Color.white;
            slot.hint.title=slot.name.text;slot.hint.category=i>=3?"유물":"재료";slot.hint.description=relic?.description??(valid?IngredientCatalog.Description(id):"보유하지 않은 유물을 모두 모았습니다.");
        }
    }
}
