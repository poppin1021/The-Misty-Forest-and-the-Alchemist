using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]public class TutorialPage
{
    public string title;
    [TextArea(2,5)]public string description;
    public string action;
    public TutorialPage(string t,string d,string a){title=t;description=d;action=a;}
}

// 강조창과 가림막은 모두 씬 Canvas에서 편집한다. 가림막은 클릭을 가로막지 않는다.
public class TutorialGuideUI:MonoBehaviour
{
    [SerializeField]private CanvasGroup visibility;
    [SerializeField]private TMP_Text title,description,instruction,nextLabel;
    [SerializeField]private Button nextButton,skipButton;
    [SerializeField]private RectTransform focusFrame;
    [SerializeField]private Vector2 focusPadding=new Vector2(20,20);
    [Header("읽기 쉬운 강조 안내")]
    [SerializeField]private TMP_Text progressLabel;
    [SerializeField]private Image[] dimPanels;
    [SerializeField]private Image focusOutline;
    [SerializeField]private Color dimColor=new Color(0,0,0,.66f);
    [SerializeField]private Color focusColor=new Color32(126,231,244,255);
    private bool dimBackground=true;
    private RectTransform target,canvas;
    private readonly Vector3[] corners=new Vector3[4];
    private Image[] focusEdges;
    public event Action Next;
    public event Action Skip;
    private void Awake(){canvas=GetComponentInParent<Canvas>().rootCanvas.transform as RectTransform;focusEdges=focusFrame.GetComponentsInChildren<Image>(true);nextButton.onClick.AddListener(()=>Next?.Invoke());skipButton.onClick.AddListener(()=>Skip?.Invoke());Hide();}
    public void Show(TutorialPage page,string progress,RectTransform focus,bool showNext,bool canNext,bool canSkip,string prompt=null,bool shade=true,bool showSkip=true)
    {
        if(visibility.alpha==0)transform.SetAsLastSibling();
        visibility.alpha=1;visibility.interactable=true;visibility.blocksRaycasts=true;
        title.text=progressLabel!=null?page.title:progress+"  "+page.title;
        if(progressLabel!=null)progressLabel.text=progress;
        description.text=page.description;instruction.text=prompt??page.action;nextLabel.text="다음";
        nextButton.gameObject.SetActive(showNext);nextButton.interactable=canNext;skipButton.interactable=canSkip;skipButton.gameObject.SetActive(showSkip);dimBackground=shade;
        target=focus;focusFrame.gameObject.SetActive(focus!=null);UpdateFocus();
    }
    public void Hide(){visibility.alpha=0;visibility.interactable=false;visibility.blocksRaycasts=false;target=null;if(focusFrame!=null)focusFrame.gameObject.SetActive(false);foreach(var dim in dimPanels??Array.Empty<Image>())if(dim!=null)dim.gameObject.SetActive(false);}
    public void Error(string message){instruction.text=message;}
    private void LateUpdate(){if(visibility.alpha>0)UpdateFocus();}
    private void UpdateFocus()
    {
        if(canvas==null)return;
        Rect bounds=canvas.rect;Vector2 min=bounds.center,max=min;
        bool focused=target!=null&&target.gameObject.activeInHierarchy;
        if(focused){target.GetWorldCorners(corners);min=max=canvas.InverseTransformPoint(corners[0]);for(int i=1;i<4;i++){Vector2 p=canvas.InverseTransformPoint(corners[i]);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}min-=focusPadding*.5f;max+=focusPadding*.5f;min=Vector2.Max(min,bounds.min);max=Vector2.Min(max,bounds.max);focusFrame.anchoredPosition=(min+max)*.5f;focusFrame.sizeDelta=Vector2.Max(Vector2.zero,max-min);}
        focusFrame.gameObject.SetActive(focused);
        foreach(var edge in focusEdges??Array.Empty<Image>())edge.color=Color.Lerp(focusColor,Color.white,(Mathf.Sin(Time.unscaledTime*3f)+1f)*.2f);
        if(dimPanels==null||dimPanels.Length!=4)return;
        if(!dimBackground){foreach(var dim in dimPanels)dim.gameObject.SetActive(false);return;}
        if(!focused){Shade(0,bounds.xMin,bounds.yMin,bounds.xMax,bounds.yMax);for(int i=1;i<4;i++)dimPanels[i].gameObject.SetActive(false);return;}
        Shade(0,bounds.xMin,max.y,bounds.xMax,bounds.yMax);
        Shade(1,bounds.xMin,bounds.yMin,bounds.xMax,min.y);
        Shade(2,bounds.xMin,min.y,min.x,max.y);
        Shade(3,max.x,min.y,bounds.xMax,max.y);
    }
    private void Shade(int i,float left,float bottom,float right,float top)
    {
        var dim=dimPanels[i];dim.gameObject.SetActive(right>left&&top>bottom);dim.color=dimColor;dim.raycastTarget=false;
        var r=dim.rectTransform;r.anchoredPosition=new Vector2((left+right)*.5f,(bottom+top)*.5f);r.sizeDelta=new Vector2(Mathf.Max(0,right-left),Mathf.Max(0,top-bottom));
    }
}
