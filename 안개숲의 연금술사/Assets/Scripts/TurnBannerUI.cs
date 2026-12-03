using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Canvas에 배치한 턴 안내를 갱신하고, 편집한 위치를 기준으로 전환 연출을 재생한다.
public class TurnBannerUI : MonoBehaviour
{
    [Header("Canvas 연결")]
    [SerializeField] private TMP_Text currentTurnText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text ownerText;
    [SerializeField] private CanvasGroup announcement;
    [SerializeField] private RectTransform bannerRect;
    [SerializeField] private Image topLine;
    [SerializeField] private Image bottomLine;

    [Header("턴별 색상")]
    [SerializeField] private Color playerTurnColor = new Color32(143, 214, 255, 255);
    [SerializeField] private Color enemyTurnColor = new Color32(255, 144, 124, 255);
    [SerializeField] private Color battleEndedColor = new Color(0.85f, 0.85f, 0.85f, 1f);

    [Header("전환 시간과 이동 거리")]
    [SerializeField, Min(0f)] private float appearDuration = 0.16f;
    [SerializeField, Min(0f)] private float holdDuration = 0.45f;
    [SerializeField, Min(0f)] private float disappearDuration = 0.16f;
    [SerializeField, Min(0f)] private float appearDistance = 110f;
    [SerializeField, Min(0f)] private float disappearDistance = 80f;

    private Vector2 restPosition;
    private int animationVersion;

    public void Initialize(TMP_Text currentTurn)
    {
        currentTurnText = currentTurn;
        restPosition = bannerRect.anchoredPosition;
        HideAnnouncement();
    }

    public void SetCurrentTurn(int turnNumber, bool enemyTurn)
    {
        string owner = enemyTurn ? "적의 턴" : "플레이어의 턴";
        currentTurnText.text = Mathf.Max(1, turnNumber) + "턴  ·  " + owner;
        currentTurnText.color = TurnColor(enemyTurn);
    }

    // 전투 코루틴이 안내가 끝날 때까지 기다린 뒤 다음 행동을 진행한다.
    public IEnumerator Play(int turnNumber, bool enemyTurn, bool continuing = false)
    {
        int version = ++animationVersion;
        GameAudioPlayer.Emit(enemyTurn ? GameSfx.EnemyTurn : GameSfx.PlayerTurn);
        SetCurrentTurn(turnNumber, enemyTurn);
        roundText.text = Mathf.Max(1, turnNumber) + "턴" + (continuing ? " · 이어하기" : "");
        ownerText.text = enemyTurn ? "적의 턴" : "플레이어의 턴";
        Color accent = TurnColor(enemyTurn);
        ownerText.color = accent;
        topLine.color = bottomLine.color = accent;
        transform.SetAsLastSibling();
        announcement.gameObject.SetActive(true);
        announcement.blocksRaycasts = true;
        float direction = enemyTurn ? 1f : -1f;

        yield return Fade(0f, 1f, direction * appearDistance, 0f, appearDuration, version);
        if (version != animationVersion) yield break;
        yield return BattlePacing.Wait(Mathf.Max(0f, holdDuration));
        if (version != animationVersion) yield break;
        yield return Fade(1f, 0f, 0f, -direction * disappearDistance, disappearDuration, version);
        if (version == animationVersion) HideAnnouncement();
    }

    private IEnumerator Fade(float from, float to, float startX, float endX, float duration, int version)
    {
        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);
        while (elapsed < duration && version == animationVersion)
        {
            elapsed += BattlePacing.DeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            announcement.alpha = Mathf.Lerp(from, to, progress);
            bannerRect.anchoredPosition = restPosition
                + new Vector2(Mathf.Lerp(startX, endX, progress), 0f);
            yield return null;
        }
        if (version == animationVersion)
        {
            announcement.alpha = to;
            bannerRect.anchoredPosition = restPosition + new Vector2(endX, 0f);
        }
    }

    public void SetBattleEnded()
    {
        animationVersion++;
        HideAnnouncement();
        currentTurnText.text = "전투 종료";
        currentTurnText.color = battleEndedColor;
    }

    private void HideAnnouncement()
    {
        announcement.blocksRaycasts = false;
        announcement.alpha = 0f;
        bannerRect.anchoredPosition = restPosition;
        announcement.gameObject.SetActive(false);
    }

    private Color TurnColor(bool enemyTurn)
    {
        return enemyTurn ? enemyTurnColor : playerTurnColor;
    }
}
