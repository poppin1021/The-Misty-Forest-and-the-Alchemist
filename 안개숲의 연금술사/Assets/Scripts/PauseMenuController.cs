using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [Header("전투와 일시정지 UI")]
    [SerializeField] private BagController bagController;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private TMP_Text pauseStatusText;

    [SerializeField] private GameObject pauseWindow;
    [SerializeField] private PauseSettingsUI settingsUI;
    public bool IsSettingsOpen => settingsUI != null && settingsUI.gameObject.activeSelf;

    public ForestExplorationUI exploration;
    public PreparationController preparation;
    private bool CanPause => bagController!=null?bagController.CanPauseBattle():exploration!=null?exploration.CanOpenMenu:preparation!=null&&preparation.CanPauseShop;
    private bool SaveCurrent(out string message) => bagController!=null?bagController.SaveBattle(out message):preparation!=null?preparation.SavePreparation(out message):ForestJourney.Commit(ForestJourney.Copy(GameSession.CurrentSave),out message);
    public bool IsPaused => isPaused;
    private bool isPaused;
    private bool isLeaving;
    private float previousTimeScale = 1f;

    private void Start()
    {
        pausePanel.SetActive(false);
        if(settingsUI!=null)settingsUI.gameObject.SetActive(false);
        pauseStatusText.text = "";
    }

    public void UseSettingsButton(Button button)
    {
        if (pauseButton != null && pauseButton != button)
        {
            pauseButton.onClick.RemoveListener(OpenPauseMenu);
            pauseButton.gameObject.SetActive(false);
        }
        pauseButton = button;
        pauseButton.onClick.RemoveListener(OpenPauseMenu);
        for (int i = 0; i < pauseButton.onClick.GetPersistentEventCount(); i++)
        {
            if (pauseButton.onClick.GetPersistentTarget(i) == this
                && pauseButton.onClick.GetPersistentMethodName(i) == nameof(OpenPauseMenu)) return;
        }
        pauseButton.onClick.AddListener(OpenPauseMenu);
    }

    private void Update()
    {
        if (exploration == null && preparation == null && !ControlBindingsUI.BlocksGameplayInput && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            HandleEscape();

        pauseButton.interactable =
            !isPaused && !isLeaving && CanPause;
    }

    // 열린 창을 먼저 닫고, 전투 화면에서는 일시정지를 전환한다.
    public void HandleEscape()
    {
        if (isLeaving || SceneTransition.IsTransitioning) return;
        if (isPaused)
        {
            if(IsSettingsOpen){CloseSettings();return;}
            ResumeGame();
            return;
        }
        if (bagController != null && bagController.TryCloseBattleMenu()) return;
        OpenPauseMenu();
    }

    public void OpenPauseMenu()
    {
        if (isPaused || isLeaving || (bagController!=null?!bagController.PauseBattle():!CanPause))
        {
            return;
        }

        previousTimeScale = Time.timeScale;
        isPaused = true;
        Time.timeScale = 0f;

        pauseStatusText.text = "";
        if(pauseWindow!=null)pauseWindow.SetActive(true);
        if(settingsUI!=null)settingsUI.gameObject.SetActive(false);
        pausePanel.SetActive(true);
        pausePanel.transform.SetAsLastSibling();
    }

    public void ResumeGame()
    {
        if (!isPaused || isLeaving)
        {
            return;
        }

        if(IsSettingsOpen&&!settingsUI.SaveAndClose())return;
        pausePanel.SetActive(false);

        Time.timeScale = previousTimeScale;
        isPaused = false;

        if(bagController!=null)bagController.ResumeBattle();
    }

    public void OpenSettings()
    {
        if(!isPaused||isLeaving||settingsUI==null)return;
        if(pauseWindow!=null)pauseWindow.SetActive(false);
        settingsUI.gameObject.SetActive(true);
    }
    public void CloseSettings()
    {
        if(!IsSettingsOpen||!settingsUI.SaveAndClose())return;
        if(pauseWindow!=null)pauseWindow.SetActive(true);
    }

    // 이전 연결을 위한 저장 메서드. 별도 저장 버튼은 표시하지 않는다.
    public void SaveGame()
    {
        if (!isPaused || isLeaving)
        {
            return;
        }

        SaveCurrent(out string message);
        pauseStatusText.text = message;
    }

    // 저장에 성공했을 때만 타이틀로 이동한다.
    public void SaveAndReturnToTitle()
    {
        if (!isPaused || isLeaving)
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded("Title"))
        {
            pauseStatusText.text = "Title 씬을 불러올 수 없습니다.";
            return;
        }

        string message;
        if (!SaveCurrent(out message))
        {
            pauseStatusText.text = message;
            return;
        }

        isLeaving = true;
        if (!SceneTransition.LoadScene("Title", CancelLeaving))
            CancelLeaving();
    }

    private void OnDestroy()
    {
        if (isPaused)
        {
            Time.timeScale = previousTimeScale;
        }
    }

    private void CancelLeaving()
    {
        isLeaving = false;
        pauseStatusText.text = "타이틀로 이동하지 못했습니다. 다시 시도해주세요.";
    }

}