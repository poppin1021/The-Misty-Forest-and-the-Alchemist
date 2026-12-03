using UnityEngine;
using UnityEngine.UI;

// 텍스처 없이 UI 정점으로 부드러운 타원 그림자를 그린다.
[RequireComponent(typeof(CanvasRenderer))]
public class GroundShadowGraphic : MaskableGraphic
{
    [SerializeField, Range(20,96)] private int segments=48;
    [SerializeField, Range(3,12)] private int softRings=8;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;if(r.width<=0||r.height<=0)return;
        int sides=Mathf.Clamp(segments,20,96),rings=Mathf.Clamp(softRings,3,12);
        vh.AddVert(r.center,color,Vector2.zero);
        for(int ring=1;ring<=rings;ring++)
        {
            float radius=(float)ring/rings;Color tint=color;tint.a*=Mathf.Pow(1f-radius*radius,2f);
            for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2f/sides;
                var point=r.center+new Vector2(Mathf.Cos(angle)*r.width*.5f*radius,Mathf.Sin(angle)*r.height*.5f*radius);
                vh.AddVert(point,tint,Vector2.zero);
            }
        }
        for(int i=0;i<sides;i++)vh.AddTriangle(0,1+i,1+(i+1)%sides);
        for(int ring=1;ring<rings;ring++)
        {
            int previous=1+(ring-1)*sides,next=previous+sides;
            for(int i=0;i<sides;i++)
            {int j=(i+1)%sides;vh.AddTriangle(previous+i,next+i,previous+j);vh.AddTriangle(previous+j,next+i,next+j);}
        }
    }
}
