using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Title과 Battle Canvas는 같은 편집 가능한 프리팹을 사용한다.
public class ControlBindingsUI:MonoBehaviour
{
    [Serializable]public class Row{public GameHotkey action;public TMP_Text label,keyText;public Button button;}
    public Row[] rows;
    public TMP_Text message;
    public Button applyButton,defaultsButton,cancelButton;
    private GameKeyBindingsData draft;
    private GameHotkey? waiting;
    private int listenAfterFrame;
    private GameObject previousSelection;
    private static ControlBindingsUI current;
    private static int blockedThroughFrame=-1;
    public static bool AnyOpen=>current!=null&&current.gameObject.activeInHierarchy;
    public static bool BlocksGameplayInput=>AnyOpen||Time.frameCount<=blockedThroughFrame;
    public bool IsOpen=>gameObject.activeInHierarchy;
    public bool IsCapturing=>waiting.HasValue;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){current=null;blockedThroughFrame=-1;}
    void Awake(){foreach(var row in rows){var action=row.action;row.button.onClick.AddListener(()=>BeginCapture(action));}applyButton.onClick.AddListener(Apply);defaultsButton.onClick.AddListener(RestoreDefaults);cancelButton.onClick.AddListener(Cancel);}
    public void Open(){previousSelection=EventSystem.current?.currentSelectedGameObject;draft=GameKeyBindings.Current.Copy();waiting=null;current=this;blockedThroughFrame=Time.frameCount+1;message.text="변경할 항목을 누르고 새 키를 입력하세요. 적용해야 저장됩니다.";gameObject.SetActive(true);transform.SetAsLastSibling();Refresh();EventSystem.current?.SetSelectedGameObject(rows.Length>0?rows[0].button.gameObject:cancelButton.gameObject);}
    public void BeginCapture(GameHotkey action){if(draft==null)return;waiting=action;listenAfterFrame=Time.frameCount+1;EventSystem.current?.SetSelectedGameObject(null);message.text=GameKeyBindings.Name(action)+"에 사용할 키를 누르세요. Esc로 입력을 취소합니다.";Refresh();}
    void Update()
    {
        if(draft==null||Keyboard.current==null)return;
        if(Keyboard.current.escapeKey.wasPressedThisFrame){blockedThroughFrame=Time.frameCount+1;if(waiting.HasValue){waiting=null;message.text="키 입력을 취소했습니다.";Refresh();}else Cancel();return;}
        if(!waiting.HasValue||Time.frameCount<=listenAfterFrame)return;
        var pressed=Keyboard.current.allKeys.FirstOrDefault(k=>k.wasPressedThisFrame);if(pressed==null)return;
        blockedThroughFrame=Time.frameCount+1;
        if(GameKeyBindings.ModifiersHeld){message.text="조합키 대신 키 하나만 눌러주세요.";return;}
        if(GameKeyBindings.TryAssign(draft,waiting.Value,pressed.keyCode,out string text)){waiting=null;Refresh();}
        message.text=text;
    }
    void Refresh(){foreach(var row in rows){row.label.text=GameKeyBindings.Name(row.action);row.keyText.text=waiting==row.action?"키 입력 대기…":GameKeyBindings.KeyName(draft.Get(row.action));}}
    public void RestoreDefaults(){draft=GameKeyBindings.Defaults();waiting=null;message.text="기본 키로 되돌렸습니다. 적용을 누르면 저장됩니다.";Refresh();}
    public void Apply(){if(draft==null)return;if(!GameKeyBindings.Save(draft,out string text)){message.text=text;return;}Cancel();}
    public void Cancel(){waiting=null;draft=null;blockedThroughFrame=Time.frameCount+1;if(current==this)current=null;gameObject.SetActive(false);if(previousSelection!=null&&previousSelection.activeInHierarchy)EventSystem.current?.SetSelectedGameObject(previousSelection);}
    void OnDisable(){if(current==this)current=null;waiting=null;draft=null;blockedThroughFrame=Time.frameCount+1;}
}
