using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// 도감과 가방의 그림/이름 항목. 상세 정보는 공용 설명창으로 보여준다.
public class GalleryEntryUI:MonoBehaviour,ITooltipSource,IPointerEnterHandler,IPointerMoveHandler,IPointerExitHandler,IScrollHandler
{
    public Image icon;
    public TMP_Text nameText,countText;
    public IngredientTooltipUI tooltip;
    [TextArea]public string detail;
    public string category;
    private bool hovered;
    private Vector2 pointer;
    private Camera pointerCamera;
    private ScrollRect scroll;
    public bool CanShowTooltip=>hovered&&isActiveAndEnabled&&!string.IsNullOrEmpty(detail)
        &&RectTransformUtility.RectangleContainsScreenPoint(transform as RectTransform,pointer,pointerCamera)
        &&(scroll==null||scroll.viewport==null||RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport,pointer,pointerCamera));
    public void Bind(Sprite sprite,string title,string group,string description,int count=-1)
    {
        Clear();icon.sprite=sprite;icon.enabled=sprite!=null;icon.preserveAspect=true;nameText.text=title;category=group;detail=description;
        if(countText!=null){countText.gameObject.SetActive(count>=0);countText.text="× "+count;}
        scroll=GetComponentInParent<ScrollRect>(true);
    }
    public void OnPointerEnter(PointerEventData e){if(e.dragging)return;hovered=true;Track(e);if(tooltip!=null&&CanShowTooltip)tooltip.Show(this,nameText.text,category,detail,pointer,pointerCamera);}
    public void OnPointerMove(PointerEventData e){Track(e);if(e.dragging){Clear();return;}if(tooltip!=null)tooltip.Move(this,pointer,pointerCamera);}
    public void OnPointerExit(PointerEventData e){Clear();}
    public void OnScroll(PointerEventData e){if(scroll!=null){scroll.OnScroll(e);e.Use();}}
    void Track(PointerEventData e){pointer=e.position;pointerCamera=e.enterEventCamera;}
    void Clear(){hovered=false;if(tooltip!=null)tooltip.Hide(this);}
    void OnDisable(){Clear();}
}
