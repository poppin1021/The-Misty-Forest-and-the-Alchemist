using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public interface ITooltipSource{bool CanShowTooltip{get;}}

// 모든 툴팁이 같은 사전과 Canvas 설명창을 사용한다. 키워드가 없으면 보조 창은 숨긴다.
public class IngredientTooltipUI:MonoBehaviour
{
    [Header("Canvas 공용 설명창 연결")]
    [SerializeField]private CanvasGroup visibility;
    [SerializeField]private RectTransform window;
    [SerializeField]private TMP_Text ingredientName,ingredientCategory,ingredientDescription;
    [Header("옆에 표시하는 키워드 설명")]
    [SerializeField]private KeywordGlossary glossary;
    [SerializeField]private RectTransform keywordWindow;
    [SerializeField]private TMP_Text keywordBody;
    [SerializeField]private ScrollRect keywordScroll;
    [SerializeField,Min(1)]private float keywordWidth=350f;
    [SerializeField,Min(0)]private float keywordGap=12f;
    [Header("표시 동작")]
    [SerializeField,Min(0)]private float hoverDelay=.25f;
    [SerializeField]private Vector2 pointerOffset=new Vector2(18,-18);
    [SerializeField,Min(0)]private float edgePadding=12;
    [SerializeField,Min(0)]private float exitGrace=.25f;
    private RectTransform canvasArea;
    private ITooltipSource source;
    private MonoBehaviour sourceObject;
    private Vector2 pointerPosition;
    private Camera pointerCamera;
    private float showAt,preferredWidth,hideAt=-1;
    private string lastKeywords;
    private BagController battleContext;
    private void Awake(){canvasArea=GetComponentInParent<Canvas>().rootCanvas.transform as RectTransform;preferredWidth=window.rect.width;battleContext=FindAnyObjectByType<BagController>();visibility.interactable=true;visibility.blocksRaycasts=true;Hide();}
    public void Show(IngredientTooltipTrigger owner,string ingredient,Vector2 position,Camera eventCamera)
        =>Show(owner,IngredientCatalog.DisplayName(ingredient),"재료",IngredientCatalog.Description(ingredient),position,eventCamera);
    public string Highlight(string text)=>glossary!=null?glossary.Highlight(text):text;
    public void ShowDefinition(ITooltipSource owner,KeywordGlossary.Entry entry,Vector2 position,Camera camera)
    {Show(owner,entry.title,"효과",entry.description,position,camera);if(keywordWindow!=null)keywordWindow.gameObject.SetActive(false);PositionWindow();}
    public bool IsOwnedBy(ITooltipSource owner)=>source==owner;
    public void Show(ITooltipSource owner,string title,string category,string description,Vector2 position,Camera eventCamera)
    {
        if(!owner.CanShowTooltip)return;source=owner;sourceObject=owner as MonoBehaviour;pointerPosition=position;pointerCamera=eventCamera;showAt=Time.unscaledTime+hoverDelay;hideAt=-1;visibility.alpha=0;visibility.blocksRaycasts=false;
        UpdateContent(owner,title,category,description);if(keywordScroll!=null)keywordScroll.verticalNormalizedPosition=1;transform.SetAsLastSibling();PositionWindow();
    }
    public void UpdateContent(ITooltipSource owner,string title,string category,string description)
    {
        if(source!=owner)return;
        if(!string.IsNullOrEmpty(title)){if(description!=null&&description.StartsWith(title+"\n"))description=description.Substring(title.Length+1);if(description!=null)description=description.Replace("\n\n"+title+"\n","\n\n");}
        if(ingredientName.text!=title)ingredientName.text=title;if(ingredientCategory.text!=category)ingredientCategory.text=category;string highlighted=glossary!=null?glossary.Highlight(description):description;if(ingredientDescription.text!=highlighted)ingredientDescription.text=highlighted;
        string text=title+"\n"+description;if(lastKeywords!=text){lastKeywords=text;UpdateKeywords(text);}
    }
    private void UpdateKeywords(string text)
    {
        if(keywordWindow==null||keywordBody==null)return;
        var entries=glossary==null?new List<KeywordGlossary.Entry>():glossary.Find(text);keywordWindow.gameObject.SetActive(entries.Count>0);var background=window.GetComponent<Image>();if(background!=null)background.raycastTarget=entries.Count>0;
        var body=new StringBuilder();foreach(var entry in entries){if(body.Length>0)body.Append("\n\n");body.Append("<b><color=#FFD166>").Append(entry.title).Append("</color></b>\n").Append(entry.description);}keywordBody.text=body.ToString();
        if(keywordScroll!=null){keywordScroll.StopMovement();keywordScroll.verticalNormalizedPosition=1;}
    }
    public void Move(ITooltipSource owner,Vector2 position,Camera eventCamera){if(source!=owner)return;pointerPosition=position;pointerCamera=eventCamera;}
    public void Hide(ITooltipSource owner){if(source!=owner)return;if(KeywordContext()){if(!CanKeepKeywords())hideAt=Time.unscaledTime+exitGrace;}else Hide();}
    public void Hide(){source=null;sourceObject=null;hideAt=-1;if(visibility!=null){visibility.alpha=0;visibility.blocksRaycasts=false;}if(keywordWindow!=null)keywordWindow.gameObject.SetActive(false);lastKeywords=null;}
    private bool KeywordContext()
    {
        if(sourceObject==null||!sourceObject.isActiveAndEnabled||SceneTransition.IsTransitioning||ControlBindingsUI.AnyOpen||keywordWindow==null||!keywordWindow.gameObject.activeSelf||visibility.alpha==0||Mouse.current==null)return false;
        bool battleBound=source is IngredientTooltipTrigger||source is EnemyTooltipTrigger||source is RecipeOptionUI||source is RecipeDetailTooltip||source is CombatStatusTooltip;
        if(battleBound&&(battleContext==null||!battleContext.CanDragTokens()))return false;
        if(source is RelicIconTooltip relic&&(RelicCollectionUI.AnyOpen||relic.owner.battle!=null&&!relic.owner.battle.CanOpenBattleMenu()))return false;
        return true;
    }
    private bool CanKeepKeywords()=>KeywordContext()&&(RectTransformUtility.RectangleContainsScreenPoint(keywordWindow,Mouse.current.position.ReadValue(),pointerCamera)||RectTransformUtility.RectangleContainsScreenPoint(window,Mouse.current.position.ReadValue(),pointerCamera));
    private void LateUpdate(){if(source==null)return;if(sourceObject==null||!sourceObject.isActiveAndEnabled){Hide();return;}if(!source.CanShowTooltip){if(!KeywordContext()){Hide();return;}if(CanKeepKeywords())hideAt=-1;else{if(hideAt<0)hideAt=Time.unscaledTime+exitGrace;if(Time.unscaledTime>=hideAt){Hide();return;}}}else hideAt=-1;if(Time.unscaledTime<showAt)return;PositionWindow();visibility.alpha=1;visibility.blocksRaycasts=true;}
    private void PositionWindow()
    {
        if(canvasArea==null||!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasArea,pointerPosition,pointerCamera,out Vector2 pointer))return;
        Rect bounds=canvasArea.rect;float availableW=Mathf.Max(1,bounds.width-2*edgePadding),availableH=Mathf.Max(1,bounds.height-2*edgePadding);
        bool side=keywordWindow!=null&&keywordWindow.gameObject.activeSelf;float mainW=Mathf.Min(preferredWidth,availableW),sideW=side?Mathf.Min(keywordWidth,availableW*.44f):0;
        float gap=side?Mathf.Min(keywordGap,availableW*.05f):0;
        if(side)mainW=Mathf.Min(mainW,Mathf.Max(1,availableW-sideW-gap));window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,mainW);LayoutRebuilder.ForceRebuildLayoutImmediate(window);
        float mainH=window.rect.height,sideH=0;
        if(side){keywordWindow.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,sideW);Canvas.ForceUpdateCanvases();float textW=Mathf.Max(1,sideW-40);float bodyH=keywordBody.GetPreferredValues(keywordBody.text,textW,Mathf.Infinity).y;sideH=Mathf.Min(availableH,Mathf.Max(150,bodyH+40));keywordWindow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,sideH);keywordBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,bodyH);LayoutRebuilder.ForceRebuildLayoutImmediate(keywordScroll.viewport);}
        float width=mainW+sideW+gap,height=Mathf.Max(mainH,sideH);bool left=pointer.x>bounds.center.x;
        float x=left?pointer.x-Mathf.Abs(pointerOffset.x)-width:pointer.x+Mathf.Abs(pointerOffset.x);x=Mathf.Clamp(x,bounds.xMin+edgePadding,bounds.xMax-edgePadding-width);
        float top=Mathf.Clamp(pointer.y+pointerOffset.y,bounds.yMin+edgePadding+Mathf.Min(height,availableH),bounds.yMax-edgePadding);
        float mainX=side&&left?x+sideW+gap:x;window.position=canvasArea.TransformPoint(new Vector3(mainX,top,0));
        if(side){float sideX=left?x:x+mainW+gap;keywordWindow.position=canvasArea.TransformPoint(new Vector3(sideX,top,0));}
    }
    private void OnDisable(){Hide();}
}
