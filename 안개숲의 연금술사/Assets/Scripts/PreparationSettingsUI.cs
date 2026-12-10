using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PreparationSettingsUI : MonoBehaviour
{
    public TitleSettingsUI settings;
    public Button openButton;
    private static PreparationSettingsUI current;
    public static bool AnyOpen => current!=null&&current.settings!=null&&current.settings.IsOpen;
    void Awake(){current=this;openButton.onClick.AddListener(Open);}
    void OnDestroy(){if(current==this)current=null;}
    void Update()
    {
        if(!ControlBindingsUI.BlocksGameplayInput&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)HandleEscape();
        openButton.interactable=!SceneTransition.IsTransitioning&&!settings.IsOpen;
    }
    public void Open(){if(!ControlBindingsUI.BlocksGameplayInput)settings.Open();}
    public void HandleEscape()
    {
        if(ControlBindingsUI.BlocksGameplayInput||SceneTransition.IsTransitioning)return;
        if(!settings.IsOpen){Open();return;}
        settings.Close();
    }
}
