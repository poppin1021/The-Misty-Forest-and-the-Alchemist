using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 지도는 Canvas에, 반복되는 노드와 선의 모양은 프리팹에 저장한다.
public class HorizontalForestMapUI : MonoBehaviour
{
    [Header("Canvas 지도 구성")]
    [SerializeField] private RectTransform paperWindow;
    [SerializeField] private RectTransform sheet;
    [SerializeField] private RectTransform leftRoll;
    [SerializeField] private RectTransform rightRoll;
    [SerializeField] private CanvasGroup ink;
    [SerializeField] private RectTransform nodeLayer;
    [SerializeField] private RectTransform lineLayer;
    [SerializeField] private RectTransform entrance;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private TMP_Text[] columnLabels;
    [SerializeField] private GameObject editorPreview;
    [Header("모양 편집용 프리팹")]
    [SerializeField] private ForestMapNodeView nodePrefab;
    [SerializeField] private Image linePrefab;
    [Header("배치와 연결선")]
    [SerializeField,Range(.03f,.15f)] private float horizontalPadding=.09f;
    [SerializeField,Min(1)] private float lineWidth=3;
    [SerializeField,Min(0)] private float nodeLineInset=40;
    [SerializeField,Range(.6f,1.3f)] private float verticalSpread=1;
    [SerializeField] private Color unopenedLine=new Color32(169,153,117,180);
    [SerializeField] private Color availableLine=new Color32(65,117,79,255);
    [SerializeField] private Color visitedLine=new Color32(177,120,35,255);
    [Header("펼침과 접힘")]
    [SerializeField,Min(.01f)] private float openDuration=.35f;
    [SerializeField,Min(.01f)] private float closeDuration=.25f;
    [SerializeField] private Vector2 paperMargins=new Vector2(90,80);
    private readonly List<GameObject> generated=new List<GameObject>();
    private readonly Dictionary<int,Vector2> points=new Dictionary<int,Vector2>();
    private ForestRunData run;
    private Action<int> onChoose;
    private Action<ForestPath> onDescribe;
    private bool selectionMode;
    private Coroutine opening;
    private float openness=1;
    private Vector2 paperSize;
    private Vector2 lastSize;
    public bool IsAnimating{get;private set;}
    public bool IsOpen=>openness>.99f&&!IsAnimating;
    public int VisibleNodeCount=>nodeLayer.GetComponentsInChildren<ForestMapNodeView>().Length;
    private void OnEnable(){if(editorPreview!=null)editorPreview.SetActive(false);Open();}
    private void OnDisable(){if(opening!=null)StopCoroutine(opening);opening=null;IsAnimating=false;}
    private void LateUpdate()
    {
        if(paperWindow==null||(transform as RectTransform).rect.size==lastSize)return;
        Measure();Build();SetReveal(openness);
    }
    private void Measure()
    {
        var rect=transform as RectTransform;
        lastSize=rect.rect.size;
        paperSize=new Vector2(Mathf.Max(400,rect.rect.width-paperMargins.x),Mathf.Max(300,rect.rect.height-paperMargins.y));
        sheet.sizeDelta=paperSize;
        leftRoll.sizeDelta=new Vector2(leftRoll.sizeDelta.x,paperSize.y+30);
        rightRoll.sizeDelta=new Vector2(rightRoll.sizeDelta.x,paperSize.y+30);
    }
    public void Show(ForestRunData data,bool canTravel,Action<int> choose=null,Action<ForestPath> describe=null)
    {
        run=data!=null&&data.initialized?data:null;selectionMode=canTravel;onChoose=choose;onDescribe=describe;
        ForestRouteGraph.Ensure(run);Measure();Build();
        if(isActiveAndEnabled)Open();
    }
    private Vector2 Position(ForestPath path)
    {
        float x=horizontalPadding+(1-horizontalPadding*2)*(path.round-1)/Mathf.Max(1,ForestJourney.RoundsFor(run)-1);
        return new Vector2((x-.5f)*paperSize.x,(path.mapY-.5f)*(paperSize.y-70)*verticalSpread);
    }
    private void Build()
    {
        foreach(var go in generated){go.SetActive(false);Destroy(go);}generated.Clear();points.Clear();
        foreach(var label in columnLabels)label.gameObject.SetActive(false);
        points[0]=new Vector2(-paperSize.x/2+20,0);entrance.anchoredPosition=points[0];
        if(run==null)
        {detailText.text="숲 입구 안내를 마치면 탐험 경로가 여기에 표시됩니다.";return;}
        int total=ForestJourney.RoundsFor(run),current=ForestRouteGraph.CurrentId(run);
        var allowed=ForestRouteGraph.Available(run).Select(n=>n.id).ToArray();
        foreach(var path in run.mapNodes)
        {
            Vector2 point=Position(path);points[path.id]=point;
            var node=Instantiate(nodePrefab,nodeLayer);node.name="Node_"+path.id+"_"+path.kind;
            (node.transform as RectTransform).anchoredPosition=point;
            bool canChoose=run.phase==ForestPhase.Paths&&allowed.Contains(path.id);
            node.Bind(this,path,canChoose,ForestRouteGraph.Visited(run,path.id),current==path.id,!selectionMode);
            generated.Add(node.gameObject);
        }
        foreach(var path in run.mapNodes)
        {
            if(path.round==1)Line(0,path.id,current==0&&run.phase==ForestPhase.Paths?availableLine:ForestRouteGraph.Visited(run,path.id)?visitedLine:unopenedLine);
            foreach(int next in path.nextNodeIds??new int[0])
            {
                Color c=ForestRouteGraph.Visited(run,path.id)&&(ForestRouteGraph.Visited(run,next)||current==next)?visitedLine
                    :current==path.id&&run.phase==ForestPhase.Paths&&allowed.Contains(next)?availableLine:unopenedLine;
                Line(path.id,next,c);
            }
        }
        detailText.text=run.phase==ForestPhase.Cleared?"첫 구역 탐험 완료 · 지나온 경로를 확인할 수 있습니다."
            :selectionMode?"초록색 노드 중 다음 장소를 선택하세요. 마우스를 올리면 장소 정보를 볼 수 있습니다."
            :"현재 위치와 지나온 길입니다. 이동할 장소는 탐험 화면에서 선택하세요.";
    }
    private void Line(int from,int to,Color tint)
    {
        if(!points.ContainsKey(from)||!points.ContainsKey(to))return;
        Vector2 a=points[from],b=points[to],delta=b-a;
        // 사용자 노드 원화의 가운데는 투명하므로 연결선을 테두리 밖에서 끝낸다.
        float startInset=from==0?14f:nodeLineInset;
        if(delta.magnitude<=startInset+nodeLineInset)return;
        Vector2 direction=delta.normalized;a+=direction*startInset;b-=direction*nodeLineInset;delta=b-a;
        var line=Instantiate(linePrefab,lineLayer);line.name="Link_"+from+"_"+to;line.color=tint;line.raycastTarget=false;
        line.rectTransform.anchoredPosition=(a+b)/2;line.rectTransform.sizeDelta=new Vector2(delta.magnitude,lineWidth);
        line.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);generated.Add(line.gameObject);
    }
    public void NodeClicked(ForestPath node,bool allowed)
    {
        if(!IsOpen||node==null)return;
        if(selectionMode&&allowed&&ForestRouteGraph.CanChoose(run,node.id))onChoose?.Invoke(node.id);
        else DescribeNode(node);
    }
    public void DescribeNode(ForestPath node)
    {
        if(!IsOpen||node==null)return;
        string state=ForestRouteGraph.Visited(run,node.id)?"방문 완료":ForestRouteGraph.CurrentId(run)==node.id?"현재 위치"
            :ForestRouteGraph.CanChoose(run,node.id)?"이동 가능":"아직 이동할 수 없는 장소";
        detailText.text=node.round+"단계 · "+ForestJourney.KindName(node.kind)+" · "+state+"\n"+node.clue.Replace("\n","  ");
        onDescribe?.Invoke(node);
    }
    public void Open()
    {
        if(!isActiveAndEnabled)return;
        if(opening!=null)StopCoroutine(opening);Measure();SetReveal(0);opening=StartCoroutine(Animate(1,openDuration));
    }
    public IEnumerator Close()
    {
        if(opening!=null){StopCoroutine(opening);opening=null;}
        yield return Animate(0,closeDuration);
    }
    private IEnumerator Animate(float target,float duration)
    {
        IsAnimating=true;float start=openness,elapsed=0;
        while(elapsed<duration){elapsed+=Time.unscaledDeltaTime;SetReveal(Mathf.Lerp(start,target,Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration))));yield return null;}
        SetReveal(target);IsAnimating=false;opening=null;
    }
    private void SetReveal(float value)
    {
        openness=value;float width=Mathf.Max(10,paperSize.x*value);
        paperWindow.sizeDelta=new Vector2(width,paperSize.y);
        leftRoll.anchoredPosition=new Vector2(-width/2-10,0);rightRoll.anchoredPosition=new Vector2(width/2+10,0);
        ink.alpha=Mathf.Clamp01((value-.35f)/.65f);ink.blocksRaycasts=value>.99f;ink.interactable=value>.99f;
    }
}
