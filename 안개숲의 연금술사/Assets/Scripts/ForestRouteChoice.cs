using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ForestRouteChoice : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailText;
    [SerializeField] private ForestMapArt mapArt;
    [SerializeField] private Image destinationIcon;
    private ForestExplorationUI owner;
    private ForestPath path;
    private void Awake() { button.onClick.AddListener(() => { if (path != null) owner.ChoosePath(path.id); }); }
    public void Bind(ForestExplorationUI controller, ForestPath choice, int index, int count)
    {
        owner = controller; path = choice;
        float x = count == 1 ? .5f : count == 2 ? (index == 0 ? .23f : .77f) : .20f + .30f * index;
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = new Vector2(x, rect.anchorMin.y);
        if (mapArt != null && destinationIcon != null) destinationIcon.sprite = mapArt.Icon(choice.kind);
        titleText.text = choice.title;
        detailText.text = ForestJourney.KindName(choice.kind) + " · " + choice.terrain;
        button.interactable = true;
    }
    public void OnPointerEnter(PointerEventData data) { if (path != null) owner.Describe(path); }
    public void OnSelect(BaseEventData data) { if (path != null) owner.Describe(path); }
}
