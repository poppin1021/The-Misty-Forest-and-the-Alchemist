using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 위치와 크기는 Canvas에서 편집한다. 이 컴포넌트는 개수/빈 칸/스크롤 상태만 갱신한다.
public class BattleMaterialsUI : MonoBehaviour
{
    public RectTransform handContent;
    public ScrollRect handScroll;
    public TMP_Text handCount, emptyHandHint, recipeText;
    public ScrollRect recipeDetails;
    string lastRecipe;
    int lastCount = -1;
    void LateUpdate()
    {
        int count = 0;
        for (int i = 0; i < handContent.childCount; i++)
            if (handContent.GetChild(i).gameObject.activeSelf) count++;
        if (count != lastCount)
        {
            lastCount = count;
            handCount.text = "손에 든 재료  " + count;
            emptyHandHint.gameObject.SetActive(count == 0);
            Canvas.ForceUpdateCanvases();
            if (handContent.rect.height <= handScroll.viewport.rect.height + 1f)
            { handScroll.StopMovement(); handScroll.verticalNormalizedPosition = 1f; }
        }
        bool visible = recipeText.gameObject.activeSelf;
        if (recipeDetails.gameObject.activeSelf != visible) recipeDetails.gameObject.SetActive(visible);
        if (visible && recipeText.text != lastRecipe)
        {
            lastRecipe = recipeText.text;
            Canvas.ForceUpdateCanvases();
            recipeDetails.StopMovement();
            recipeDetails.verticalNormalizedPosition = 1f;
        }
    }
}
