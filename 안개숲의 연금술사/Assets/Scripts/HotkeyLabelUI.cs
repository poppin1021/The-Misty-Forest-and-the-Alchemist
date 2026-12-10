using TMPro;
using UnityEngine;

public class HotkeyLabelUI:MonoBehaviour
{
    public GameHotkey action;
    public string label;
    public TMP_Text text;
    public UIHoverHint hint;
    private string previous;
    void OnEnable(){previous=null;Refresh();}
    void LateUpdate(){Refresh();}
    public void Refresh()
    {
        string value=label+"  "+GameKeyBindings.KeyName(GameKeyBindings.Current.Get(action));
        if(previous==value)return;previous=value;if(text!=null)text.text=value;if(hint!=null)hint.title=value;
    }
}
