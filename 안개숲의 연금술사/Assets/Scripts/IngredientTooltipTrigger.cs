using UnityEngine;
using UnityEngine.EventSystems;

// 손패·가마솥 재료의 마우스 입력을 하나의 공용 설명창에 전달한다.
public class IngredientTooltipTrigger : MonoBehaviour, ITooltipSource,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
{
    private IngredientTooltipUI tooltip;
    private BagController battle;
    private string ingredient;
    private bool isHovered;
    private bool isDragging;

    public bool CanShowTooltip => isActiveAndEnabled && isHovered && !isDragging
        && battle != null && battle.CanDragTokens();

    public void Initialize(IngredientTooltipUI tooltipUI, string ingredientName, BagController controller)
    {
        tooltip = tooltipUI;
        ingredient = ingredientName;
        battle = controller;
        isHovered = false;
        isDragging = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData.dragging) return;
        isHovered = true;
        if (tooltip != null)
            tooltip.Show(this, ingredient, eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (tooltip != null && !eventData.dragging)
            tooltip.Move(this, eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isDragging = false;
        if (tooltip != null) tooltip.Hide(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (tooltip != null) tooltip.Hide(this);
    }

    public void HideForDrag()
    {
        isDragging = true;
        if (tooltip != null) tooltip.Hide(this);
    }

    private void OnDisable()
    {
        isHovered = false;
        isDragging = false;
        if (tooltip != null) tooltip.Hide(this);
    }
}
