using UnityEngine;
using UnityEngine.UI;

// 마우스와 키보드 모두 실제로 버튼이 실행됐을 때만 소리를 낸다.
[RequireComponent(typeof(Button))]
public class GameButtonSound : MonoBehaviour
{
    public GameSfx cue=GameSfx.UiClick;
    private Button button;
    private void OnEnable(){if(button==null)button=GetComponent<Button>();button.onClick.AddListener(Click);}
    private void OnDisable(){if(button!=null)button.onClick.RemoveListener(Click);}
    private void Click(){if(button!=null&&button.IsInteractable())GameAudioPlayer.Emit(cue);}
}
