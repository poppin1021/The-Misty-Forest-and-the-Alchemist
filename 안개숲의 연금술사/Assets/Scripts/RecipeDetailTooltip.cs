using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 두 재료를 넣은 뒤 고정 설명에도 공용 키워드 툴팁을 연결한다.
public class RecipeDetailTooltip:MonoBehaviour,ITooltipSource,IPointerEnterHandler,IPointerMoveHandler,IPointerExitHandler
{
    public BagController battle;
    public TMP_Text detail;
    public IngredientTooltipUI tooltip;
    private bool hovered;
    public bool CanShowTooltip=>hovered&&isActiveAndEnabled&&battle!=null&&battle.CanDragTokens()&&battle.TutorialCauldronCount==2;
    public void OnPointerEnter(PointerEventData e){hovered=true;if(CanShowTooltip)tooltip.Show(this,"제조할 물약","물약 효과",detail.text,e.position,e.enterEventCamera);}
    public void OnPointerMove(PointerEventData e){if(CanShowTooltip){tooltip.UpdateContent(this,"제조할 물약","물약 효과",detail.text);tooltip.Move(this,e.position,e.enterEventCamera);}}
    public void OnPointerExit(PointerEventData e){Clear();}
    private void Clear(){hovered=false;if(tooltip!=null)tooltip.Hide(this);}
    private void OnDisable(){Clear();}
}
