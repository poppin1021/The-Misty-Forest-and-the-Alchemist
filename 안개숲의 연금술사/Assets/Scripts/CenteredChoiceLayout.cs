using UnityEngine;

// 저장된 선택지를 개수에 맞춰 가운데 정렬한다. Y 위치와 크기는 Canvas에서 수정한다.
[ExecuteAlways]
public class CenteredChoiceLayout : MonoBehaviour
{
    public RectTransform[] choices;
    [Min(0)] public float gap=24;
    void LateUpdate(){Refresh();}
    public void Refresh()
    {
        if(choices==null)return;
        float width=0;int count=0;
        foreach(var r in choices)if(r!=null&&r.gameObject.activeSelf){width+=r.rect.width;count++;}
        if(count==0)return;
        width+=gap*(count-1);float left=-width*.5f;
        foreach(var r in choices)
        {
            if(r==null||!r.gameObject.activeSelf)continue;
            float w=r.rect.width;var min=r.anchorMin;var max=r.anchorMax;min.x=max.x=.5f;
            r.anchorMin=min;r.anchorMax=max;var size=r.sizeDelta;size.x=w;r.sizeDelta=size;
            var p=r.anchoredPosition;p.x=left+w*r.pivot.x;r.anchoredPosition=p;left+=w+gap;
        }
    }
}
