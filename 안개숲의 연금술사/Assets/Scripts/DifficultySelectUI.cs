using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 이미지, 글씨, 버튼과 위치는 Title Canvas에 저장한다.
public class DifficultySelectUI:MonoBehaviour
{
    public TMP_Text titleText,hardLockText,errorText;
    public Button normalButton,hardButton,cancelButton;
    public TMP_Text normalButtonText,hardButtonText;
    private Func<RunDifficulty,bool> onSelected;
    private Action onCancelled;
    public bool IsOpen=>gameObject.activeSelf;
    void Awake(){normalButton.onClick.AddListener(()=>Select(RunDifficulty.Normal));hardButton.onClick.AddListener(()=>Select(RunDifficulty.Hard));cancelButton.onClick.AddListener(Cancel);}
    public void Open(int slot,Func<RunDifficulty,bool> selected,Action cancelled)
    {
        onSelected=selected;onCancelled=cancelled;titleText.text="슬롯 "+slot+" · 난이도 선택";errorText.text="";
        bool unlocked=DifficultyProgress.HardUnlocked;hardButton.interactable=unlocked;
        hardLockText.gameObject.SetActive(false);hardLockText.text="노말 모드 클리어 후 해금";
        normalButtonText.text="노말로 시작";hardButtonText.text=unlocked?"하드로 시작":"잠김";
        gameObject.SetActive(true);transform.SetAsLastSibling();
    }
    void Update(){if(!ControlBindingsUI.BlocksGameplayInput&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Cancel();}
    void Select(RunDifficulty mode)
    {
        if(!IsOpen||onSelected==null)return;
        if(!DifficultyRules.CanStart(mode)){SetMessage("노말 모드를 먼저 클리어해주세요.");return;}
        if(onSelected(mode))Hide();
    }
    public void SetMessage(string message){errorText.text=message;}
    public void Cancel(){if(!IsOpen)return;var callback=onCancelled;Hide();callback?.Invoke();}
    public void Hide(){onSelected=null;onCancelled=null;gameObject.SetActive(false);}
}
