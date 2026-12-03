using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ForestMapNodeView : MonoBehaviour,IPointerEnterHandler,ISelectHandler
{
    [SerializeField] private ForestMapNodeGraphic shape;
    [SerializeField] private TMP_Text kindLabel;
    [SerializeField] private TMP_Text stateLabel;
    [SerializeField] private Button button;
    [Header("사용자 MAP 원화 (Canvas와 프리팹에서 수정)")]
    [SerializeField] private Image nodeRing;
    [SerializeField] private Image currentRing;
    [SerializeField] private Image availableMarker;
    [SerializeField] private Image visitedMark;
    [SerializeField] private Sprite normalRingSprite;
    [SerializeField] private Sprite eliteRingSprite;
    [Header("장소 아이콘: 전투 / 정예 / 채집 / 이벤트 / 상점 / 휴식 / 보스")]
    [SerializeField] private Image kindIcon;
    [SerializeField] private Sprite[] kindSprites = new Sprite[7];
    private HorizontalForestMapUI owner;
    public ForestPath Path{get;private set;}
    private bool selectable;
    private void Awake(){button.onClick.AddListener(()=>{if(owner!=null)owner.NodeClicked(Path,selectable);});}
    public void Bind(HorizontalForestMapUI map,ForestPath path,bool canChoose,bool visited,bool current,bool readOnly)
    {
        owner=map;Path=path;selectable=canChoose&&!readOnly;
        shape.SetKind(path.kind);
        bool useArt = nodeRing != null && normalRingSprite != null;
        shape.enabled = !useArt;
        if (useArt)
        {
            nodeRing.sprite = (path.kind == ForestNodeKind.Elite || path.kind == ForestNodeKind.Boss) && eliteRingSprite != null ? eliteRingSprite : normalRingSprite;
            nodeRing.color = new Color(1f, 1f, 1f, current || canChoose || visited ? 1f : .62f);
            nodeRing.enabled = true;
            if (currentRing != null) currentRing.enabled = current;
            if (availableMarker != null) availableMarker.enabled = canChoose;
            if (visitedMark != null) visitedMark.enabled = visited && !current;
        }
        Color border=current?new Color32(192,132,32,255):canChoose?new Color32(54,116,87,255):visited?new Color32(106,119,93,255):new Color32(150,139,114,255);
        Color fill=current?new Color32(255,219,139,255):canChoose?new Color32(215,238,195,255):visited?new Color32(216,211,180,255):new Color32(232,219,183,255);
        shape.SetColors(border,fill);kindLabel.text=ShortName(path.kind);
        int iconIndex=KindIconIndex(path.kind);
        Sprite icon=kindSprites!=null&&iconIndex<kindSprites.Length?kindSprites[iconIndex]:null;
        if(kindIcon!=null)
        {
            kindIcon.sprite=icon;kindIcon.enabled=icon!=null;
            kindIcon.color=new Color(1,1,1,current||canChoose||visited?1f:.65f);
        }
        kindLabel.gameObject.SetActive(kindIcon==null||icon==null);
        kindLabel.color=current||canChoose?new Color32(39,47,35,255):new Color32(108,99,77,255);
        stateLabel.text=current?"현재 위치":visited?"방문 완료":canChoose?"이동 가능":"";
        stateLabel.color=current?new Color32(122,79,19,255):new Color32(46,91,61,255);
        button.interactable=canChoose||readOnly;
        // 비활성 노드도 형태와 글씨는 읽을 수 있게 색상 변화는 직접 관리한다.
        button.transition=Selectable.Transition.None;
    }
    public static string ShortName(ForestNodeKind kind)
    {switch(kind){case ForestNodeKind.Battle:return "전투";case ForestNodeKind.Elite:return "정예";case ForestNodeKind.Forage:return "이벤트";case ForestNodeKind.Event:return "이벤트";case ForestNodeKind.Merchant:return "상인";case ForestNodeKind.Rest:return "휴식";default:return "보스";}}
    public static int KindIconIndex(ForestNodeKind kind)
    {switch(kind){case ForestNodeKind.Battle:return 0;case ForestNodeKind.Elite:return 1;case ForestNodeKind.Forage:return 2;case ForestNodeKind.Event:return 3;case ForestNodeKind.Merchant:return 4;case ForestNodeKind.Rest:return 5;default:return 6;}}
    public void OnPointerEnter(PointerEventData e){if(owner!=null)owner.DescribeNode(Path);}
    public void OnSelect(BaseEventData e){if(owner!=null)owner.DescribeNode(Path);}
}
