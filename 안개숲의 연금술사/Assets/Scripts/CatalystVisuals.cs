using UnityEngine;

[CreateAssetMenu(menuName="안개숲/촉매제 아이콘")]
public class CatalystVisuals:ScriptableObject
{
    public Sprite heat,amplify,draw,guard;
    public Sprite Get(string id){switch(id){case "catalyst_heat":return heat;case "catalyst_amplify":return amplify;case "catalyst_draw":return draw;case "catalyst_guard":return guard;default:return null;}}
}
