using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 조합 설명의 노란 키워드 위에서 해당 효과 하나만 설명한다.
public class RecipeDetailTooltip:MonoBehaviour,ITooltipSource,IPointerEnterHandler,IPointerMoveHandler,IPointerExitHandler
{
    public BagController battle;
    public TMP_Text detail;
    public IngredientTooltipUI tooltip;
    public KeywordGlossary glossary;
    private bool hovered;
    private KeywordGlossary.Entry current;
    public bool CanShowTooltip=>hovered&&current!=null&&isActiveAndEnabled&&battle!=null&&battle.CanDragTokens()&&battle.TutorialCauldronCount==2;
    public void OnPointerEnter(PointerEventData e){hovered=true;Refresh(e);}
    public void OnPointerMove(PointerEventData e){Refresh(e);}
    private void Refresh(PointerEventData e)
    {
        if(!hovered||battle==null||!battle.CanDragTokens()||battle.TutorialCauldronCount!=2||glossary==null){Clear();return;}
        detail.ForceMeshUpdate();int hit=TMP_TextUtilities.FindIntersectingCharacter(detail,e.position,e.enterEventCamera,true);
        var next=hit>=0&&hit<detail.textInfo.characterCount?glossary.AtRichTextIndex(detail.text,detail.textInfo.characterInfo[hit].index):null;
        if(next==null){current=null;tooltip.Hide(this);return;}
        bool changed=current!=next;current=next;
        if(changed||!tooltip.IsOwnedBy(this))tooltip.ShowDefinition(this,current,e.position,e.enterEventCamera);
        else tooltip.Move(this,e.position,e.enterEventCamera);
    }
    public void OnPointerExit(PointerEventData e){Clear();}
    private void Clear(){hovered=false;current=null;if(tooltip!=null)tooltip.Hide(this);}
    private void OnDisable(){Clear();}
}
