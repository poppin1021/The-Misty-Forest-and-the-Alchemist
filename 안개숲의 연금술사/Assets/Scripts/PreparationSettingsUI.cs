using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PreparationSettingsUI : MonoBehaviour
{
    public PauseMenuController pauseMenu;
    public Button openButton;
    private static PreparationSettingsUI current;
    public static bool AnyOpen => current!=null&&current.pauseMenu!=null&&current.pauseMenu.IsPaused;
    void Awake(){current=this;openButton.onClick.AddListener(Open);}
    void OnDestroy(){if(current==this)current=null;}
    void Update()
    {
        if(!ControlBindingsUI.BlocksGameplayInput&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)HandleEscape();
        openButton.interactable=!SceneTransition.IsTransitioning&&!pauseMenu.IsPaused;
    }
    public void Open(){if(!ControlBindingsUI.BlocksGameplayInput)pauseMenu.OpenPauseMenu();}
    public void HandleEscape()
    {
        if(ControlBindingsUI.BlocksGameplayInput||SceneTransition.IsTransitioning)return;
        pauseMenu.HandleEscape();
    }
}
