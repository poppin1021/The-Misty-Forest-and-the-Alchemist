using UnityEngine;
using UnityEngine.EventSystems;

public class CombatStatusTooltip : MonoBehaviour,ITooltipSource,IPointerEnterHandler,IPointerMoveHandler,IPointerExitHandler
{
    [SerializeField] private BagController battle;
    [SerializeField] private IngredientTooltipUI tooltip;
    [SerializeField] private bool player;
    [SerializeField] private CombatMark key;
    private bool hovered;private Vector2 position;private Camera camera;private int revision=-1;
    public bool CanShowTooltip=>isActiveAndEnabled&&hovered&&battle!=null&&battle.CanDragTokens();
    public void OnPointerEnter(PointerEventData e){hovered=true;position=e.position;camera=e.enterEventCamera;Show();}
    public void OnPointerMove(PointerEventData e){position=e.position;camera=e.enterEventCamera;if(hovered)tooltip.Move(this,position,camera);}
    public void OnPointerExit(PointerEventData e){hovered=false;tooltip.Hide(this);}
    private void Show()
    {
        if(!CanShowTooltip)return;revision=battle.EnemyTooltipRevision;
        tooltip.Show(this,player?"플레이어 상태":"몬스터 상태","효과 설명",battle.CombatDescription(player,key),position,camera);
    }
    private void LateUpdate(){if(hovered&&revision!=battle.EnemyTooltipRevision)Show();}
    private void OnDisable(){hovered=false;if(tooltip!=null)tooltip.Hide(this);}
}
