using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 지도 그림 위의 일곱 표식도 Canvas의 Image와 Button으로 저장한다.
public class ForestMapUI : MonoBehaviour
{
    [Serializable]
    public class Node
    {
        public Image frame;
        public Image icon;
        public TMP_Text label;
        public TMP_Text status;
        public Button button;
    }
    [SerializeField] private ForestMapArt art;
    [SerializeField] private Node[] nodes;
    [SerializeField] private Image entranceMarker;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private Color currentColor = new Color32(184,143,66,255);
    [SerializeField] private Color visitedColor = new Color32(53,79,70,245);
    [SerializeField] private Color unknownColor = new Color32(35,36,49,220);
    private ForestRunData run;
    private int currentIndex;
    private void Awake()
    { for(int i=0;i<nodes.Length;i++){int index=i;nodes[i].button.onClick.AddListener(()=>Describe(index));} }
    private void OnEnable() { Refresh(GameSession.CurrentSave?.forestRun); }
    public void Refresh(ForestRunData data)
    {
        run=data!=null&&data.initialized?data:null;
        int completed=run?.completedRounds??0;
        bool active=run!=null&&(run.phase==ForestPhase.Encounter||run.phase==ForestPhase.Reward);
        currentIndex=active?completed:completed-1;
        entranceMarker.color=currentIndex<0?currentColor:visitedColor;
        for(int i=0;i<nodes.Length;i++)
        {
            bool visited=run?.visits!=null&&i<run.visits.Length;
            bool current=active&&i==completed;
            ForestNodeKind kind=visited?run.visits[i].kind:current?run.activePath.kind:ForestNodeKind.Event;
            nodes[i].icon.sprite=visited||current?art.Icon(kind):art.unknownIcon;
            nodes[i].icon.color=visited||current?Color.white:new Color(1,1,1,.48f);
            nodes[i].frame.color=i==currentIndex?currentColor:visited?visitedColor:unknownColor;
            nodes[i].label.text=(i+1)+". "+(visited||current?ForestJourney.KindName(kind):"미확인");
            nodes[i].status.text=i==currentIndex?(run?.phase==ForestPhase.Cleared?"탐험 완료":"현재 위치"):visited?"지나온 길":"안개 속";
        }
        detailText.text=currentIndex<0?"숲 입구 · 갈림길에서 다음 장소를 선택하세요."
            :active?"현재 위치 · "+run.activePath.title:"지나온 길을 눌러 탐험 기록을 확인하세요.";
    }
    public void Describe(int index)
    {
        if(run==null){detailText.text="아직 탐험한 장소가 없습니다.";return;}
        if(run.visits!=null&&index<run.visits.Length)
        {var visit=run.visits[index];detailText.text=visit.round+". "+visit.title+" · "+visit.outcome;}
        else if(index==currentIndex&&run.activePath!=null)
            detailText.text="현재 위치 · "+run.activePath.title+" · "+ForestJourney.KindName(run.activePath.kind);
        else detailText.text="아직 안개에 가려진 장소입니다. 갈림길에서 길을 선택하며 발견할 수 있습니다.";
    }
}
