using UnityEngine;
using UnityEngine.UI;

// 그림자 자체는 Canvas에 배치하고, 발밑 위치와 쓰러질 때의 투명도만 따라간다.
[ExecuteAlways]
[RequireComponent(typeof(GroundShadowGraphic))]
public class ActorGroundShadowUI : MonoBehaviour
{
    public Image actor;
    [Range(.2f,1.2f)] public float widthScale=.65f;
    [Min(4f)] public float height=30f;
    public Vector2 footOffset=new Vector2(0,-2);
    [Range(0f,1f)] public float opacity=.36f;
    private GroundShadowGraphic graphic;
    private RectTransform area;
    private void OnEnable(){graphic=GetComponent<GroundShadowGraphic>();area=transform as RectTransform;Refresh();}
    private void LateUpdate(){Refresh();}
    public void Refresh()
    {
        if(graphic==null)graphic=GetComponent<GroundShadowGraphic>();if(area==null)area=transform as RectTransform;
        if(actor==null||area.parent==null){graphic.enabled=false;return;}
        graphic.enabled=actor.isActiveAndEnabled&&actor.color.a>.001f;
        if(!graphic.enabled)return;
        Rect drawn=EnemyReadoutAnchorUI.DrawnRect(actor);
        var foot=actor.rectTransform.TransformPoint(new Vector2(drawn.center.x,drawn.yMin));
        var local=area.parent.InverseTransformPoint(foot);
        area.anchoredPosition=new Vector2(local.x,local.y)+footOffset;
        area.sizeDelta=new Vector2(Mathf.Clamp(drawn.width*widthScale,50,520),height);
        graphic.color=new Color(.025f,.035f,.03f,opacity*actor.color.a);graphic.raycastTarget=false;
    }
}
