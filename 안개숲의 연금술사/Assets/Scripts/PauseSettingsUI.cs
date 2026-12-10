using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PauseSettingsUI:MonoBehaviour
{
    public Button controlsButton;
    public ControlBindingsUI controlsPanel;
    public Slider volume;
    public TMP_Text volumeText,message;
    void Awake(){volume.onValueChanged.AddListener(Preview);if(controlsButton!=null)controlsButton.onClick.AddListener(OpenControls);}
    public void OpenControls(){foreach(var drop in GetComponentsInChildren<TMP_Dropdown>(true))if(drop.IsExpanded)drop.Hide();controlsPanel?.Open();}
    void OnEnable(){float v=(GameSettings.Current??GameSettings.Load()).masterVolume;volume.SetValueWithoutNotify(v);Preview(v);message.text="연출 속도는 선택하면 저장됩니다.";}
    void Preview(float value){AudioListener.volume=value;volumeText.text=Mathf.RoundToInt(value*100)+"%";}
    public bool SaveAndClose()
    {
        var data=(GameSettings.Current??GameSettings.Load()).Copy();data.masterVolume=volume.value;
        if(!GameSettings.Save(data,out string text)){message.text=text;return false;}
        gameObject.SetActive(false);return true;
    }
    void OnDisable(){AudioListener.volume=(GameSettings.Current??GameSettings.Load()).masterVolume;}
}
