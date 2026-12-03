using UnityEngine;
using UnityEngine.EventSystems;

// 메뉴 이름과 설명은 아이콘에 마우스를 올렸을 때 공용 Canvas 설명창에 표시한다.
public class UIHoverHint:MonoBehaviour,ITooltipSource,IPointerEnterHandler,IPointerMoveHandler,IPointerExitHandler
{
    public IngredientTooltipUI tooltip;
    public string title,category;
    [TextArea]public string description;
    private bool hovered;
    public bool CanShowTooltip=>isActiveAndEnabled&&hovered;
    public void OnPointerEnter(PointerEventData e){hovered=true;if(tooltip!=null)tooltip.Show(this,title,category,description,e.position,e.enterEventCamera);}
    public void OnPointerMove(PointerEventData e){if(tooltip!=null)tooltip.Move(this,e.position,e.enterEventCamera);}
    public void OnPointerExit(PointerEventData e){hovered=false;if(tooltip!=null)tooltip.Hide(this);}
    void OnDisable(){hovered=false;if(tooltip!=null)tooltip.Hide(this);}
}
