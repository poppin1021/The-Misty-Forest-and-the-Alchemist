using TMPro;
using UnityEngine;
using UnityEngine.UI;

public interface ITooltipSource
{
    bool CanShowTooltip { get; }
}

// 재료와 적의 정보가 함께 사용하는 Canvas 설명창이다.
public class IngredientTooltipUI : MonoBehaviour
{
    [Header("Canvas 공용 설명창 연결")]
    [SerializeField] private CanvasGroup visibility;
    [SerializeField] private RectTransform window;
    [SerializeField] private TMP_Text ingredientName;
    [SerializeField] private TMP_Text ingredientCategory;
    [SerializeField] private TMP_Text ingredientDescription;

    [Header("표시 동작")]
    [SerializeField, Min(0f)] private float hoverDelay = 0.25f;
    [SerializeField] private Vector2 pointerOffset = new Vector2(18f, -18f);
    [SerializeField, Min(0f)] private float edgePadding = 12f;

    private RectTransform canvasArea;
    private ITooltipSource source;
    private MonoBehaviour sourceObject;
    private Vector2 pointerPosition;
    private Camera pointerCamera;
    private float showAt;
    private float preferredWidth;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        canvasArea = GetComponentInParent<Canvas>().rootCanvas.transform as RectTransform;
        preferredWidth = window.rect.width;
        visibility.interactable = false;
        visibility.blocksRaycasts = false;
        Hide();
    }

    public void Show(IngredientTooltipTrigger owner, string ingredient, Vector2 position, Camera eventCamera)
    {
        Show(owner, IngredientCatalog.DisplayName(ingredient),
            IngredientCatalog.IsAdditive(ingredient) ? "첨가제" : "기본 재료",
            IngredientCatalog.Description(ingredient), position, eventCamera);
    }

    public bool IsOwnedBy(ITooltipSource owner) => source == owner;

    public void Show(ITooltipSource owner, string title, string category, string description,
        Vector2 position, Camera eventCamera)
    {
        if (!owner.CanShowTooltip) return;
        source = owner;
        sourceObject = owner as MonoBehaviour;
        pointerPosition = position;
        pointerCamera = eventCamera;
        showAt = Time.unscaledTime + hoverDelay;
        visibility.alpha = 0f;

        UpdateContent(owner, title, category, description);
        transform.SetAsLastSibling();
        PositionWindow();
    }

    public void UpdateContent(ITooltipSource owner, string title, string category, string description)
    {
        if (source != owner) return;
        if (ingredientName.text != title) ingredientName.text = title;
        if (ingredientCategory.text != category) ingredientCategory.text = category;
        if (ingredientDescription.text != description) ingredientDescription.text = description;
    }

    public void Move(ITooltipSource owner, Vector2 position, Camera eventCamera)
    {
        if (source != owner) return;
        pointerPosition = position;
        pointerCamera = eventCamera;
    }

    public void Hide(ITooltipSource owner)
    {
        if (source == owner) Hide();
    }

    public void Hide()
    {
        source = null;
        sourceObject = null;
        visibility.alpha = 0f;
    }

    private void LateUpdate()
    {
        if (source == null) return;
        if (sourceObject == null || !source.CanShowTooltip)
        {
            Hide();
            return;
        }
        if (Time.unscaledTime < showAt) return;
        PositionWindow();
        visibility.alpha = 1f;
    }

    // 편집한 창 너비를 기준으로 높이는 내용에 맞추고, 네 모서리를 Canvas 안에 둔다.
    private void PositionWindow()
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasArea, pointerPosition, pointerCamera, out Vector2 localPointer)) return;

        float availableWidth = Mathf.Max(1f, canvasArea.rect.width - edgePadding * 2f);
        window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(preferredWidth, availableWidth));
        LayoutRebuilder.ForceRebuildLayoutImmediate(window);
        window.position = canvasArea.TransformPoint(localPointer + pointerOffset);
        window.GetWorldCorners(corners);
        Vector2 minimum = canvasArea.InverseTransformPoint(corners[0]);
        Vector2 maximum = minimum;
        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 corner = canvasArea.InverseTransformPoint(corners[i]);
            minimum = Vector2.Min(minimum, corner);
            maximum = Vector2.Max(maximum, corner);
        }

        Rect bounds = canvasArea.rect;
        float shiftX = Mathf.Max(0f, bounds.xMin + edgePadding - minimum.x)
            + Mathf.Min(0f, bounds.xMax - edgePadding - maximum.x);
        float shiftY = Mathf.Max(0f, bounds.yMin + edgePadding - minimum.y)
            + Mathf.Min(0f, bounds.yMax - edgePadding - maximum.y);
        window.position += canvasArea.TransformVector(new Vector3(shiftX, shiftY, 0f));
    }

    private void OnDisable()
    {
        Hide();
    }
}
