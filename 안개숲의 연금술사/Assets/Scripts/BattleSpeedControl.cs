using TMPro;
using UnityEngine;

public class BattleSpeedControl : MonoBehaviour
{
    public TMP_Dropdown dropdown;
    public TMP_Text message;
    void Awake()
    {
        dropdown.ClearOptions();dropdown.AddOptions(new System.Collections.Generic.List<string>{"기본 1배","빠르게 1.5배","매우 빠르게 2배"});
        dropdown.onValueChanged.AddListener(Changed);
    }
    void OnEnable(){float speed=BattlePacing.Speed;dropdown.SetValueWithoutNotify(speed>=2?2:speed>=1.5?1:0);dropdown.RefreshShownValue();}
    void Changed(int index)
    {
        var data=(GameSettings.Current??GameSettings.Load()).Copy();data.battleSpeed=new[]{1f,1.5f,2f}[Mathf.Clamp(index,0,2)];
        bool ok=GameSettings.Save(data,out string text);if(message!=null)message.text=text;
        if(!ok)OnEnable();
    }
}
