using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class TutorialPage
{
    public string title;
    [TextArea(2,5)] public string description;
    public string action;
    public TutorialPage(string t,string d,string a) { title=t;description=d;action=a; }
}

// 패널, 텍스트, 버튼, 강조 테두리를 모두 씬 Canvas에 저장한다.
public class TutorialGuideUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup visibility;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text instruction;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button skipButton;
    [SerializeField] private RectTransform focusFrame;
    [SerializeField] private Vector2 focusPadding=new Vector2(12,12);
    private RectTransform target;
    private RectTransform canvas;
    private readonly Vector3[] corners=new Vector3[4];
    public event Action Next;
    public event Action Skip;
    private void Awake()
    {
        canvas=GetComponentInParent<Canvas>().rootCanvas.transform as RectTransform;
        nextButton.onClick.AddListener(()=>Next?.Invoke());skipButton.onClick.AddListener(()=>Skip?.Invoke());
        Hide();
    }
    public void Show(TutorialPage page,string progress,RectTransform focus,bool showNext,bool canNext,bool canSkip,string prompt=null)
    {
        if(visibility.alpha==0)transform.SetAsLastSibling();
        visibility.alpha=1;visibility.interactable=true;visibility.blocksRaycasts=true;
        title.text=progress+"  "+page.title;description.text=page.description;
        instruction.text=prompt??page.action;nextLabel.text="다음";
        nextButton.gameObject.SetActive(showNext);nextButton.interactable=canNext;skipButton.interactable=canSkip;
        target=focus;focusFrame.gameObject.SetActive(focus!=null);
    }
    public void Hide()
    {
        visibility.alpha=0;visibility.interactable=false;visibility.blocksRaycasts=false;
        target=null;if(focusFrame!=null)focusFrame.gameObject.SetActive(false);
    }
    public void Error(string message) { instruction.text=message; }
    private void LateUpdate()
    {
        if(target==null||canvas==null||!focusFrame.gameObject.activeSelf)return;
        target.GetWorldCorners(corners);
        Vector2 min=canvas.InverseTransformPoint(corners[0]),max=min;
        for(int i=1;i<4;i++){Vector2 point=canvas.InverseTransformPoint(corners[i]);min=Vector2.Min(min,point);max=Vector2.Max(max,point);}
        focusFrame.anchoredPosition=(min+max)/2;focusFrame.sizeDelta=max-min+focusPadding;
    }
}
