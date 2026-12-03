using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;

// 몬스터 그림의 표시 높이에 맞추되, 이름/예고의 내부 배치는 Canvas에서 편집한다.
public class EnemyReadoutAnchorUI : MonoBehaviour
{
    public Image enemyImage;
    public Vector2 aboveHeadOffset = new Vector2(0,12);
    Sprite lastSprite;
    Vector2 lastSize, lastOffset;
    void LateUpdate() { Refresh(); }
    public void Refresh()
    {
        if (enemyImage == null) return;
        var size = enemyImage.rectTransform.rect.size;
        if (lastSprite == enemyImage.sprite && lastSize == size && lastOffset == aboveHeadOffset) return;
        lastSprite = enemyImage.sprite; lastSize = size; lastOffset = aboveHeadOffset;
        var rect = transform as RectTransform;
        rect.anchoredPosition = new Vector2(aboveHeadOffset.x, DrawnRect(enemyImage).yMax + aboveHeadOffset.y);
    }
    public static Rect DrawnRect(Image image)
    {
        Rect r=image.rectTransform.rect;
        if(image.sprite==null)return r;
        var s=image.sprite.rect.size;
        if(image.preserveAspect&&s.x>0&&s.y>0)
        {
            float ratio=s.x/s.y;
            if(r.width/r.height>ratio){float old=r.width;r.width=r.height*ratio;r.x+=(old-r.width)*image.rectTransform.pivot.x;}
            else{float old=r.height;r.height=r.width/ratio;r.y+=(old-r.height)*image.rectTransform.pivot.y;}
        }
        var p=DataUtility.GetPadding(image.sprite);
        return Rect.MinMaxRect(r.x+r.width*p.x/s.x,r.y+r.height*p.y/s.y,r.xMax-r.width*p.z/s.x,r.yMax-r.height*p.w/s.y);
    }
}
