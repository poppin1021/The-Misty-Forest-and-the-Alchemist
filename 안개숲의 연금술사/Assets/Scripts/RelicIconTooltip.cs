using UnityEngine;
using UnityEngine.EventSystems;

// Canvas에 저장된 유물 아이콘에 연결한다. 클릭은 상위 보유 유물 버튼이 처리한다.
public class RelicIconTooltip : MonoBehaviour, ITooltipSource, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    public RelicCollectionUI owner;
    public IngredientTooltipUI tooltip;
    [HideInInspector] public string relicId;
    bool hovered;
    public bool CanShowTooltip => hovered && isActiveAndEnabled && owner != null &&
        !RelicCollectionUI.AnyOpen && !SceneTransition.IsTransitioning &&
        RelicCatalog.Find(relicId) != null && (owner.battle == null || owner.battle.CanOpenBattleMenu());
    public void OnPointerEnter(PointerEventData e)
    {
        hovered = true;
        var relic = RelicCatalog.Find(relicId);
        if (tooltip != null && relic != null)
            tooltip.Show(this, relic.name, "유물 · 클릭해서 전체 보기", relic.description, e.position, e.enterEventCamera);
    }
    public void OnPointerMove(PointerEventData e) { if (tooltip != null) tooltip.Move(this, e.position, e.enterEventCamera); }
    public void OnPointerExit(PointerEventData e) { Clear(); }
    void OnDisable() { Clear(); }
    void Clear() { hovered = false; if (tooltip != null) tooltip.Hide(this); }
}
