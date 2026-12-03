using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

// 후보에는 완성 물약과 이름만 표시하고, 조합법은 공용 설명창에 표시한다.
public class RecipeOptionUI : MonoBehaviour, ITooltipSource,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    [FormerlySerializedAs("ingredientIcon")]
    [SerializeField] private Image potionIcon;
    [SerializeField] private TMP_Text potionNameText;
    private IngredientTooltipUI tooltip;
    private BagController battle;
    private ScrollRect scroll;
    private string title, recipe;
    private bool hovered;
    private Vector2 pointer;
    private Camera pointerCamera;

    public bool CanShowTooltip => hovered && isActiveAndEnabled && battle != null
        && battle.CanDragTokens() && !string.IsNullOrEmpty(recipe)
        && RectTransformUtility.RectangleContainsScreenPoint(transform as RectTransform, pointer, pointerCamera)
        && (scroll == null || scroll.viewport == null
            || RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, pointer, pointerCamera));

    public void Setup(Sprite sprite, string potionName, string requiredIngredients,
        IngredientTooltipUI tooltipUI, BagController controller)
    {
        Clear();
        potionIcon.sprite = sprite;
        potionIcon.preserveAspect = true;
        potionIcon.enabled = sprite != null;
        potionNameText.text = potionName;
        title = potionName;
        recipe = requiredIngredients;
        tooltip = tooltipUI;
        battle = controller;
        scroll = GetComponentInParent<ScrollRect>(true);
    }
    public void OnPointerEnter(PointerEventData e)
    {
        if (e.dragging) return;
        hovered = true; Track(e);
        if (tooltip != null && CanShowTooltip)
            tooltip.Show(this, title, "물약 조합법", recipe, pointer, pointerCamera);
    }
    public void OnPointerMove(PointerEventData e)
    {
        Track(e);
        if (e.dragging) { Clear(); return; }
        if (tooltip != null) tooltip.Move(this, pointer, pointerCamera);
    }
    public void OnPointerExit(PointerEventData e) { Clear(); }
    private void OnDisable() { Clear(); }
    private void Track(PointerEventData e) { pointer = e.position; pointerCamera = e.enterEventCamera; }
    private void Clear() { hovered = false; if (tooltip != null) tooltip.Hide(this); }
}
