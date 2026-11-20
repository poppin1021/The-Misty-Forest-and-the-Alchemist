using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 적의 행동 예고와 상태이상 글씨가 같은 Canvas 설명창을 사용한다.
public class EnemyTooltipTrigger : MonoBehaviour, ITooltipSource,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
{
    public enum TooltipKind { Intent, StatusEffects }

    [SerializeField] private TooltipKind kind;
    [SerializeField] private BagController battle;
    [SerializeField] private IngredientTooltipUI tooltip;
    [SerializeField] private TMP_Text sourceText;

    private bool isHovered;
    private Vector2 pointerPosition;
    private Camera pointerCamera;
    private string currentTitle;
    private int lastRevision = -1;

    public bool CanShowTooltip => isActiveAndEnabled && isHovered && battle != null
        && battle.CanDragTokens() && !string.IsNullOrEmpty(sourceText.text)
        && !string.IsNullOrEmpty(currentTitle);

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData.dragging) return;
        isHovered = true;
        UpdatePointer(eventData);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (eventData.dragging) return;
        UpdatePointer(eventData);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        currentTitle = null;
        if (tooltip != null) tooltip.Hide(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnPointerExit(eventData);
    }

    private void UpdatePointer(PointerEventData eventData)
    {
        pointerPosition = eventData.position;
        pointerCamera = eventData.enterEventCamera;
        RefreshHover();
    }

    private void LateUpdate()
    {
        if (isHovered && battle != null && lastRevision != battle.EnemyTooltipRevision)
            RefreshHover();
    }

    private void RefreshHover()
    {
        if (tooltip == null || battle == null) return;
        lastRevision = battle.EnemyTooltipRevision;
        if (!isHovered || !battle.CanDragTokens() || string.IsNullOrEmpty(sourceText.text))
        {
            tooltip.Hide(this);
            return;
        }

        string title;
        string description;
        string category;
        if (kind == TooltipKind.Intent)
        {
            title = "적의 다음 행동";
            category = "공격 예고";
            description = battle.GetEnemyIntentTooltip();
        }
        else
        {
            int line = FindStatusLine();
            if (!battle.TryGetEnemyStatusTooltip(line, out title, out description))
            {
                currentTitle = null;
                tooltip.Hide(this);
                return;
            }
            category = "상태이상";
        }

        bool changed = currentTitle != title;
        currentTitle = title;
        if (changed || !tooltip.IsOwnedBy(this))
            tooltip.Show(this, title, category, description, pointerPosition, pointerCamera);
        else
        {
            tooltip.UpdateContent(this, title, category, description);
            tooltip.Move(this, pointerPosition, pointerCamera);
        }
    }

    // 화면에서 줄바꿈이 생겨도 원래 상태이상 한 항목에 연결한다.
    private int FindStatusLine()
    {
        sourceText.ForceMeshUpdate();
        int visualLine = TMP_TextUtilities.FindIntersectingLine(sourceText, pointerPosition, pointerCamera);
        if (visualLine < 0) return -1;
        int character = sourceText.textInfo.lineInfo[visualLine].firstCharacterIndex;
        if (character >= sourceText.textInfo.characterCount) return -1;
        int textIndex = sourceText.textInfo.characterInfo[character].index;
        int line = 0;
        for (int i = 0; i < textIndex; i++)
            if (sourceText.text[i] == '\n') line++;
        return line;
    }

    private void OnDisable()
    {
        isHovered = false;
        currentTitle = null;
        if (tooltip != null) tooltip.Hide(this);
    }
}
