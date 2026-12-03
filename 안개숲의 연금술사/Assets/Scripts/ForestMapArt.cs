using UnityEngine;

[CreateAssetMenu(menuName="안개숲/지도 이미지 모음")]
public class ForestMapArt : ScriptableObject
{
    public Sprite mapBackground;
    public Sprite crossroadsBackground;
    [Tooltip("일반 전투, 정예, 채집, 이벤트, 상인, 휴식, 보스 순서")]
    public Sprite[] kindIcons;
    public Sprite unknownIcon;
    public Sprite Icon(ForestNodeKind kind)
    { int i=(int)kind;return kindIcons!=null&&i>=0&&i<kindIcons.Length?kindIcons[i]:unknownIcon; }
}
