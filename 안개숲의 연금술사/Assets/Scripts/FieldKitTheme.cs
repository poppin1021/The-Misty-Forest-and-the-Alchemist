using UnityEngine;
using TMPro;

// B안의 공통 원화와 색상. 레이아웃은 씬/프리팹의 RectTransform에서 편집한다.
[CreateAssetMenu(menuName="안개숲/B안 UI 테마")]
public class FieldKitTheme:ScriptableObject
{
 public Sprite window,button,primaryButton,leather,handMat,paper;
 public TMP_FontAsset font;
 public Color cream=new Color32(238,228,209,255),ink=new Color32(48,40,32,255);
 public Color olive=new Color32(140,148,99,255),honey=new Color32(196,154,94,255);
 public Color muted=new Color32(191,176,155,255),armor=new Color32(56,104,161,255);
 public Color windowTint=new Color(1f,.97f,.91f,.94f),backdrop=new Color(0.06f,.05f,.04f,.55f);
}
