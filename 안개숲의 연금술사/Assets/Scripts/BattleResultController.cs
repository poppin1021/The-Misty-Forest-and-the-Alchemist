using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BattleResultController : MonoBehaviour
{
    [Header("전투와 결과 화면")]
    [SerializeField] private BagController bagController;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultMessageText;

    [Header("결과 화면 버튼")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button returnToTitleButton;
    [SerializeField] private Button continueExplorationButton;
    private bool forestVictory;
    private bool tutorialVictory;
    private bool isDefeat;
    private bool defeatFinalized;

    [Header("Canvas 연출 연결")]
    [SerializeField] private RectTransform resultWindow;
    [SerializeField] private CanvasGroup resultVisibility;
    [SerializeField] private CanvasGroup windowVisibility;

    [Header("마지막 피격 후 대기와 쓰러짐")]
    [SerializeField, Min(0f)] private float resultDelay = 0.35f;
    [SerializeField, Min(0f)] private float defeatDuration = 0.45f;
    [SerializeField, Min(0f)] private float defeatDropDistance = 35f;
    [SerializeField] private Color defeatedTint = new Color(.35f, .37f, .40f, 0f);

    [Header("결과창 등장")]
    [SerializeField, Min(0f)] private float backdropFadeDuration = 0.18f;
    [SerializeField, Min(0f)] private float windowFadeDuration = 0.22f;
    [SerializeField, Range(.5f, 1f)] private float initialWindowScale = .94f;

    [Header("승리 결과창 등장 완료 후 연결")]
    [SerializeField] private UnityEvent victoryPresented = new UnityEvent();

    private bool hasResult;
    private bool isPresenting;
    private bool isLeaving;
    private Coroutine presentationRoutine;
    private Vector3 windowRestScale;
    private Image defeatedVisual;
    private Vector2 defeatedStartPosition;
    private Color defeatedStartColor;

    private void Awake()
    {
        // 기존 씬도 동일한 결과창을 사용하도록 빠진 컴포넌트 연결을 보완한다.
        if (resultWindow == null) resultWindow = resultTitleText.transform.parent as RectTransform;
        if (resultVisibility == null)
        {
            resultVisibility = resultPanel.GetComponent<CanvasGroup>();
            if (resultVisibility == null) resultVisibility = resultPanel.AddComponent<CanvasGroup>();
        }
        if (windowVisibility == null)
        {
            windowVisibility = resultWindow.GetComponent<CanvasGroup>();
            if (windowVisibility == null) windowVisibility = resultWindow.gameObject.AddComponent<CanvasGroup>();
        }
        windowRestScale = resultWindow.localScale;
        resultPanel.SetActive(false);
        if (retryButton != null) retryButton.gameObject.SetActive(false);
        returnToTitleButton.onClick.AddListener(ReturnToTitle);
        if (continueExplorationButton != null)
        {
            continueExplorationButton.onClick.AddListener(ContinueExploration);
            continueExplorationButton.gameObject.SetActive(false);
        }
    }

    // 전투 입력은 BagController에서 즉시 잠그고, 표시 연출은 여기서 순서대로 진행한다.
    public void ShowResult(bool isVictory)
    {
        if (hasResult) return;
        hasResult = true;
        tutorialVictory = isVictory && TutorialFlow.IsBattle(GameSession.CurrentSave);
        forestVictory = isVictory && ForestJourney.IsActiveBattle(GameSession.CurrentSave);
        isDefeat = !isVictory;
        if (retryButton != null) retryButton.gameObject.SetActive(false);
        if (continueExplorationButton != null)
        {
            continueExplorationButton.gameObject.SetActive(forestVictory || tutorialVictory);
            continueExplorationButton.interactable = false;
            continueExplorationButton.GetComponentInChildren<TMP_Text>(true).text =
                tutorialVictory ? "숲으로 들어가기" : GameSession.CurrentSave?.forestRun?.activePath?.kind == ForestNodeKind.Boss ? "탐험 결과" : "보상 받기";
        }
        isPresenting = true;
        returnToTitleButton.interactable = false;
        resultTitleText.text = isVictory ? "전투 승리" : "전투 패배";
        resultMessageText.text = isVictory
            ? (tutorialVictory ? "첫 물약으로 길을 열었습니다.\n이제 안개의 원인을 찾아 숲으로 들어갑시다." : "숲의 짐승을 물리쳤습니다.")
            : "마기에 잠식된 숲에서 쓰러졌습니다.\n이번 탐험은 끝났습니다. 새 게임으로 다시 시작하세요.";
        if (isDefeat) FinalizeDefeat();
        presentationRoutine = StartCoroutine(PresentResult(isVictory));
    }

    private IEnumerator PresentResult(bool isVictory)
    {
        yield return bagController.WaitForFinalCombatVisuals();
        if (resultDelay > 0f) yield return BattlePacing.WaitRealtime(resultDelay);
        yield return AnimateDefeat(bagController.GetDefeatedVisual(isVictory));

        resultVisibility.alpha = 0f;
        resultVisibility.interactable = false;
        resultVisibility.blocksRaycasts = true;
        windowVisibility.alpha = 0f;
        resultWindow.localScale = windowRestScale * initialWindowScale;
        resultPanel.transform.SetAsLastSibling();
        resultPanel.SetActive(true);
        yield return FadeBackdrop();
        yield return RevealWindow();
        GameAudioPlayer.Emit(isVictory ? GameSfx.Victory : GameSfx.Defeat);
        if (forestVictory || tutorialVictory) EnsureForestVictorySaved();

        isPresenting = false;
        presentationRoutine = null;
        resultVisibility.interactable = true;
        returnToTitleButton.interactable = true;
        if (continueExplorationButton != null) continueExplorationButton.interactable = true;
        if (isVictory) victoryPresented?.Invoke();
    }

    private IEnumerator AnimateDefeat(Image image)
    {
        if (image == null) yield break;
        defeatedVisual = image;
        RectTransform rect = image.rectTransform;
        defeatedStartPosition = rect.anchoredPosition;
        defeatedStartColor = image.color;
        Vector2 endPosition = defeatedStartPosition + Vector2.down * defeatDropDistance;
        float elapsed = 0f;
        while (elapsed < defeatDuration)
        {
            elapsed += BattlePacing.UnscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / defeatDuration));
            rect.anchoredPosition = Vector2.Lerp(defeatedStartPosition, endPosition, progress);
            image.color = Color.Lerp(defeatedStartColor, defeatedTint, progress);
            yield return null;
        }
        rect.anchoredPosition = endPosition;
        image.color = defeatedTint;
    }

    private IEnumerator FadeBackdrop()
    {
        float elapsed = 0f;
        while (elapsed < backdropFadeDuration)
        {
            elapsed += BattlePacing.UnscaledDeltaTime;
            resultVisibility.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / backdropFadeDuration));
            yield return null;
        }
        resultVisibility.alpha = 1f;
    }

    private IEnumerator RevealWindow()
    {
        float elapsed = 0f;
        while (elapsed < windowFadeDuration)
        {
            elapsed += BattlePacing.UnscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / windowFadeDuration));
            windowVisibility.alpha = progress;
            resultWindow.localScale = windowRestScale * Mathf.Lerp(initialWindowScale, 1f, progress);
            yield return null;
        }
        windowVisibility.alpha = 1f;
        resultWindow.localScale = windowRestScale;
    }

    private void OnDisable()
    {
        if (presentationRoutine == null) return;
        StopCoroutine(presentationRoutine);
        presentationRoutine = null;
        if (defeatedVisual != null)
        {
            defeatedVisual.rectTransform.anchoredPosition = defeatedStartPosition;
            defeatedVisual.color = defeatedStartColor;
        }
        if (resultWindow != null) resultWindow.localScale = windowRestScale;
        if (resultPanel != null) resultPanel.SetActive(false);
        isPresenting = false;
        hasResult = false;
    }


    private bool FinalizeDefeat()
    {
        if (!isDefeat || defeatFinalized) return true;
        defeatFinalized = RunLifecycle.End(GameSession.SlotNumber, GameSession.CurrentSave, out string message);
        if (!defeatFinalized) resultMessageText.text = message;
        return defeatFinalized;
    }

    private bool EnsureForestVictorySaved()
    {
        if (tutorialVictory)
        {
            if (GameSession.CurrentSave?.tutorial?.completed == true) return true;
            GameSaveData nextTutorial = bagController.CreateTutorialVictoryData();
            if (nextTutorial == null) { resultMessageText.text = "숲 입구 진행을 확인하지 못했습니다."; return false; }
            if (!ForestJourney.Commit(nextTutorial, out string error)) { resultMessageText.text = error; return false; }
            return true;
        }
        if (!forestVictory) return true;
        ForestRunData run = GameSession.CurrentSave?.forestRun;
        if (run != null && (run.phase == ForestPhase.Reward || run.phase == ForestPhase.Cleared)) return true;
        GameSaveData next = bagController.CreateForestVictoryData();
        if (next == null) { resultMessageText.text = "탐험 진행을 확인하지 못했습니다."; return false; }
        bool gainedCoins = next.coins > GameSession.CurrentSave.coins;
        if (!ForestJourney.Commit(next, out string message)) { resultMessageText.text = message; return false; }
        if (gainedCoins) GameAudioPlayer.Emit(GameSfx.Coin);
        int healed = next.forestRun?.lastVictoryHeal ?? 0;
        if (healed > 0) resultMessageText.text += "\n약초 찻잔: 체력 " + healed + " 회복";
        return true;
    }

    public void ContinueExploration()
    {
        if (!CanLeave() || (!forestVictory && !tutorialVictory)) return;
        if (!Application.CanStreamedLevelBeLoaded(ForestJourney.Scene))
        { resultMessageText.text = "Exploration 씬을 찾지 못했습니다."; return; }
        if (!EnsureForestVictorySaved()) return;
        BeginLeaving();
        if (!SceneTransition.LoadScene(ForestJourney.Scene, CancelLeaving)) CancelLeaving();
    }

    private void ReturnToTitle()
    {
        if (!CanLeave())
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded("Title"))
        {
            resultMessageText.text =
                "Title 씬을 불러올 수 없습니다.\nScene List를 확인해주세요.";
            return;
        }

        if (!EnsureForestVictorySaved() || !FinalizeDefeat()) return;
        if (isDefeat) GameSession.Clear();
        BeginLeaving();
        if (!SceneTransition.LoadScene("Title", CancelLeaving))
            CancelLeaving();
    }

    private bool CanLeave()
    {
        return hasResult
            && !isPresenting
            && resultPanel.activeSelf
            && !isLeaving;
    }

    private void BeginLeaving()
    {
        isLeaving = true;

        returnToTitleButton.interactable = false;

        Time.timeScale = 1f;
    }

    private void CancelLeaving()
    {
        isLeaving = false;
        returnToTitleButton.interactable = true;
        resultMessageText.text = "화면을 전환하지 못했습니다. 다시 시도해주세요.";
    }

}
