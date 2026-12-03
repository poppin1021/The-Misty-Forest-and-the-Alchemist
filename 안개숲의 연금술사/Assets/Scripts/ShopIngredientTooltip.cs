using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class ShopIngredientTooltip : MonoBehaviour,ITooltipSource,IPointerEnterHandler,IPointerMoveHandler,IPointerExitHandler
{
    private IngredientTooltipUI tooltip;
    private int index;
    private bool hovered;
    private Action<int> inspected;
    public bool CanShowTooltip=>isActiveAndEnabled&&hovered;
    public void Initialize(IngredientTooltipUI ui,int ingredientIndex,Action<int> onInspect)
    {tooltip=ui;index=ingredientIndex;inspected=onInspect;}
    public void OnPointerEnter(PointerEventData data)
    {
        hovered=true;inspected?.Invoke(index);
        if(tooltip==null)return;
        string name=PreparationMarket.GetIngredientName(index);
        string category=IngredientCatalog.IsBase(name)?"기본 재료":"첨가제";
        string detail=IngredientCatalog.Description(name);
        if(name=="홍등열매")detail+="\n\n대표 조합  홍등열매 + 갑각잎\n돌격 물약 · 적에게 피해 6 / 방어도 4";
        else if(name=="갑각잎")detail+="\n\n대표 조합  갑각잎 + 갑각잎\n철벽 물약 · 방어도 8";
        tooltip.Show(this,IngredientCatalog.DisplayName(name),category,detail,data.position,data.enterEventCamera);
    }
    public void OnPointerMove(PointerEventData data){if(tooltip!=null)tooltip.Move(this,data.position,data.enterEventCamera);}
    public void OnPointerExit(PointerEventData data){hovered=false;if(tooltip!=null)tooltip.Hide(this);}
    private void OnDisable(){hovered=false;if(tooltip!=null)tooltip.Hide(this);}
}
