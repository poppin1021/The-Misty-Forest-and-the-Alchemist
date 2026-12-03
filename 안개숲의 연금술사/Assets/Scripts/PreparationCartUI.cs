using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 장바구니 내용만 갱신한다. 위치와 그림은 Preparation Canvas에서 수정한다.
public class PreparationCartUI : MonoBehaviour
{
    [Serializable] public class Row { public GameObject root; public Image icon; public TMP_Text text; }
    public Row[] rows;
    public TMP_Text summary;
    public void Refresh(PreparationShopData shop)
    {
        int row = 0;
        for (int i=0;i<shop.cartCounts.Length;i++)
        {
            if(shop.cartCounts[i]<=0)continue;
            var r=rows[row++];r.root.SetActive(true);
            r.icon.sprite=ingredientSprites[i];r.icon.enabled=r.icon.sprite!=null;
            r.text.text=PreparationMarket.GetDisplayName(i)+" × "+shop.cartCounts[i];
        }
        for(;row<rows.Length;row++)rows[row].root.SetActive(false);
        summary.text="총 "+PreparationMarket.GetTotalCount(shop)+"개\n구매 금액 "+PreparationMarket.GetTotalCost(shop)+" 코인";
    }
    public Sprite[] ingredientSprites;
}
