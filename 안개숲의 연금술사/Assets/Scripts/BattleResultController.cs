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
        retryButton.onClick.AddListener(RetryBattle);
        returnToTitleButton.onClick.AddListener(ReturnToTitle);
    }

    // 전투 입력은 BagController에서 즉시 잠그고, 표시 연출은 여기서 순서대로 진행한다.
    public void ShowResult(bool isVictory)
    {
        if (hasResult) return;
        hasResult = true;
        isPresenting = true;
        retryButton.interactable = false;
        returnToTitleButton.interactable = false;
        resultTitleText.text = isVictory ? "전투 승리" : "전투 패배";
        resultMessageText.text = isVictory
            ? "숲의 짐승을 물리쳤습니다."
            : "숲의 짐승에게 쓰러졌습니다.\n재료 조합을 바꿔 다시 도전해보세요.";
        presentationRoutine = StartCoroutine(PresentResult(isVictory));
    }

    private IEnumerator PresentResult(bool isVictory)
    {
        yield return bagController.WaitForFinalCombatVisuals();
        if (resultDelay > 0f) yield return new WaitForSecondsRealtime(resultDelay);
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

        isPresenting = false;
        presentationRoutine = null;
        resultVisibility.interactable = true;
        retryButton.interactable = true;
        returnToTitleButton.interactable = true;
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
            elapsed += Time.unscaledDeltaTime;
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
            elapsed += Time.unscaledDeltaTime;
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
            elapsed += Time.unscaledDeltaTime;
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


    // 현재 재료 구성을 유지한 재도전 상태를 저장하고 전투를 다시 연다.
    private void RetryBattle()
    {
        if (!CanLeave())
        {
            return;
        }

        GameSaveData retryData =
            bagController.CreateRetryData();

        if (!Application.CanStreamedLevelBeLoaded(retryData.sceneName))
        {
            resultMessageText.text =
                "전투 씬을 불러올 수 없습니다.\nScene List를 확인해주세요.";
            return;
        }

        int slotNumber = GameSession.SlotNumber;

        // 타이틀에서 슬롯을 선택하고 들어온 경우 파일에도 저장한다.
        if (slotNumber >= 1 && slotNumber <= 3)
        {
            if (!SaveSystem.Save(slotNumber, retryData))
            {
                resultMessageText.text =
                    "재도전 정보를 저장하지 못했습니다.\n다시 시도해주세요.";
                return;
            }
        }

        GameSession.SelectSave(slotNumber, retryData);

        BeginLeaving();
        if (!SceneTransition.LoadScene(retryData.sceneName, CancelLeaving))
            CancelLeaving();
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

        retryButton.interactable = false;
        returnToTitleButton.interactable = false;

        Time.timeScale = 1f;
    }

    private void CancelLeaving()
    {
        isLeaving = false;
        retryButton.interactable = true;
        returnToTitleButton.interactable = true;
        resultMessageText.text = "화면을 전환하지 못했습니다. 다시 시도해주세요.";
    }

}
