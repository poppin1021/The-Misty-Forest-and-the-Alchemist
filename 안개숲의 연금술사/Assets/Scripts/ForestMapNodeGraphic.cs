using UnityEngine;
using UnityEngine.UI;

// 원화 없이 꼭짓점만으로 원·마름모·사각형·육각형을 그린다.
[RequireComponent(typeof(CanvasRenderer))]
public class ForestMapNodeGraphic : MaskableGraphic
{
    [SerializeField,Range(3,32)] private int sides=24;
    [SerializeField] private float angle=0;
    [SerializeField,Min(1)] private float border=3;
    [SerializeField] private Color centerColor=new Color32(248,235,198,255);
    public void SetKind(ForestNodeKind kind)
    {
        sides=kind==ForestNodeKind.Elite||kind==ForestNodeKind.Event?4:kind==ForestNodeKind.Merchant?4:kind==ForestNodeKind.Boss||kind==ForestNodeKind.Forage?6:24;
        angle=kind==ForestNodeKind.Merchant?45:0;SetVerticesDirty();
    }
    public void SetColors(Color rim,Color fill){color=rim;centerColor=fill;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();Rect r=rectTransform.rect;float radius=Mathf.Min(r.width,r.height)/2;
        Polygon(vh,r.center,radius,color);Polygon(vh,r.center,Mathf.Max(0,radius-border),centerColor);
    }
    private void Polygon(VertexHelper vh,Vector2 center,float radius,Color tint)
    {
        int start=vh.currentVertCount;vh.AddVert(center,tint,Vector2.zero);
        for(int i=0;i<sides;i++){float a=(angle+90+i*360f/sides)*Mathf.Deg2Rad;vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,tint,Vector2.zero);}
        for(int i=0;i<sides;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%sides);
    }
}
