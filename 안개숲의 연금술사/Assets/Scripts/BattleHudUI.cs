using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 외형은 Canvas에서 편집하고, 이 컴포넌트는 표시 데이터와 메뉴 동작을 담당한다.
public class BattleHudUI : MonoBehaviour
{
    [Header("상단 상태 표시")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text armorText;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private bool iconLabels;
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private TMP_Text currentTurnText;
    [SerializeField] private TMP_Text pouchCountText;
    [SerializeField] private Button mapButton;
    [SerializeField] private Button pouchButton;
    [SerializeField] private Button codexButton;
    [SerializeField] private Button settingsButton;

    [Header("전투 진행 안내")]
    [SerializeField] private CanvasGroup progress;
    [SerializeField] private TMP_Text progressText;
    [SerializeField, Min(0.01f)] private float progressDuration = 1.6f;
    [SerializeField, Min(0.01f)] private float progressFadeDuration = 0.25f;

    [Header("공용 메뉴 창")]
    [SerializeField] private RectTransform modal;
    [SerializeField] private TMP_Text modalTitle;
    [SerializeField] private Button closeButton;
    [SerializeField] private RectTransform mapPage;
    [SerializeField] private TMP_Text mapLocationText;
    [SerializeField] private ForestMapUI forestMap;
    [SerializeField] private RectTransform pouchPage;
    [SerializeField] private RectTransform codexPage;

    [Header("전체 재료 주머니")]
    [SerializeField] private GameObject emptyPouchMessage;
    [SerializeField] private PouchSlot[] pouchSlots;

    [SerializeField] private PotionCodexUI potionGallery;

    [Header("물약 도감")]
    [SerializeField] private ScrollRect codexScroll;
    [SerializeField] private TMP_Text codexText;
    [SerializeField] private TMP_Text basicTab;
    [SerializeField] private TMP_Text additiveTab;
    [SerializeField] private Color activeTabColor = new Color32(220, 188, 128, 255);
    [SerializeField] private Color inactiveTabColor = new Color32(246, 240, 223, 255);

    [Serializable]
    private class PouchSlot
    {
        public string ingredient;
        public GameObject root;
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text amountText;
    }

    [SerializeField] private HorizontalForestMapUI routeMap;
    private Coroutine closingMap;
    private BagController battle;
    public ForestExplorationUI exploration;
    private bool CanOpenMenu => battle != null ? battle.CanOpenBattleMenu() : exploration != null && exploration.CanOpenMenu;
    private void Start(){if(exploration!=null){modal.gameObject.SetActive(false);ClearProgress();}}
    private float progressUntil;
    private string basicRecipes;
    private string additiveRecipes;

    public TMP_Text TurnText => currentTurnText;
    public bool IsPanelOpen => modal != null && modal.gameObject.activeSelf;

    public void Initialize(BagController controller, PauseMenuController pauseMenu, string area)
    {
        battle = controller;
        var run = GameSession.CurrentSave?.forestRun;
        locationText.text = TutorialFlow.IsBattle(GameSession.CurrentSave) ? "안개숲 · 숲 입구 연습"
            : iconLabels ? "안개숲 · " + (run?.activePath?.round ?? 1) + " / " + ForestJourney.RoundsFor(run) : area;
        locationText.text += " · "+DifficultyRules.Name(DifficultyRules.ModeOf(GameSession.CurrentSave));
        mapLocationText.text = "현재 위치\n" + area+" · "+DifficultyRules.Name(DifficultyRules.ModeOf(GameSession.CurrentSave));
        UpdateCounters();
        modal.gameObject.SetActive(false);
        ClearProgress();
        if (pauseMenu != null) pauseMenu.UseSettingsButton(settingsButton);
        else settingsButton.interactable = false;
    }

    public void SetPlayerStatus(int hp, int maxHp, int armor, bool afterheat)
    {
        if (iconLabels) {
            healthText.text = $"{hp} / {maxHp}";
            if (armorText != null) armorText.text = armor.ToString();
        } else healthText.text = $"연금술사    체력 {hp} / {maxHp}    방어도 {armor}" + (afterheat ? "    잔열" : "");
    }

    public void ShowProgress(string message)
    {
        ClearProgress();
    }

    public void ClearProgress()
    {
        progressUntil = 0f;
        progress.alpha = 0f;
        progress.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (battle == null && exploration == null) return;
        UpdateCounters();
        bool available = CanOpenMenu;
        mapButton.interactable = available && !TutorialFlow.IsBattle(GameSession.CurrentSave);
        pouchButton.interactable = available;
        codexButton.interactable = available;
        if (progressUntil > 0f)
        {
            float remaining = progressUntil - Time.unscaledTime;
            progress.alpha = Mathf.Clamp01(remaining / progressFadeDuration);
            if (remaining <= 0f) progressUntil = 0f;
        }
    }

    private int lastCoins = -1, lastCount = -1;
    private void UpdateCounters()
    {
        int coins = GameSession.CurrentSave?.coins ?? 0;
        int count = battle?.PouchIngredients.Count ?? GameSession.CurrentSave?.bagTokens?.Length ?? 0;
        if (lastCoins != coins && coinText != null) coinText.text = coins.ToString();
        if (lastCount != count && pouchCountText != null) pouchCountText.text = iconLabels ? count.ToString() : "주머니 " + count;
        lastCoins = coins; lastCount = count;
    }

    public bool ToggleHotkeyPage(GameHotkey action)
    {
        var page=action==GameHotkey.Map?mapPage:action==GameHotkey.Pouch?pouchPage:codexPage;
        if(IsPanelOpen){if(!page.gameObject.activeSelf)return false;ClosePanel();return true;}
        if(action==GameHotkey.Map)OpenMap();else if(action==GameHotkey.Pouch)OpenPouch();else OpenCodex();return IsPanelOpen;
    }

    public void OpenMap()
    {
        if(exploration!=null){exploration.ToggleJournalHotkey();return;}
        if (!CanOpenMenu || TutorialFlow.IsBattle(GameSession.CurrentSave)) return;
        if (routeMap != null) routeMap.Show(GameSession.CurrentSave?.forestRun, false);
        else if (forestMap != null) forestMap.Refresh(GameSession.CurrentSave?.forestRun);
        OpenPanel("지도", mapPage);
    }

    public void OpenCodex()
    {
        if (!CanOpenMenu) return;
        OpenPanel("물약 도감", codexPage);
        ShowBasicRecipes();
    }

    public void OpenPouch()
    {
        if (!CanOpenMenu) return;
        IReadOnlyList<string> ingredients = battle != null ? battle.PouchIngredients : GameSession.CurrentSave?.bagTokens ?? Array.Empty<string>();
        Dictionary<string, int> counts = new Dictionary<string, int>();
        foreach (string ingredient in ingredients)
        {
            string name = IngredientCatalog.Normalize(ingredient);
            if (string.IsNullOrEmpty(name)) continue;
            counts.TryGetValue(name, out int count);
            counts[name] = count + 1;
        }

        foreach (PouchSlot slot in pouchSlots)
        {
            counts.TryGetValue(IngredientCatalog.Normalize(slot.ingredient), out int count);
            slot.root.SetActive(count > 0);
            if(battle!=null)slot.icon.sprite = battle.GetTokenSprite(slot.ingredient);
            slot.icon.enabled = slot.icon.sprite != null;
            slot.nameText.text = IngredientCatalog.DisplayName(slot.ingredient);
            slot.amountText.text = $"× {count}";
        }
        emptyPouchMessage.SetActive(counts.Count == 0);
        OpenPanel($"주머니 · 전체 재료 {ingredients.Count}개", pouchPage);
    }

    private void OpenPanel(string title, RectTransform page)
    {
        if (closingMap != null) { StopCoroutine(closingMap); closingMap = null; }
        modalTitle.text = title;
        mapPage.gameObject.SetActive(page == mapPage);
        pouchPage.gameObject.SetActive(page == pouchPage);
        codexPage.gameObject.SetActive(page == codexPage);
        transform.SetAsLastSibling();
        modal.gameObject.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(closeButton.gameObject);
    }

    public void ClosePanel()
    {
        if (!IsPanelOpen) return;
        if (mapPage.gameObject.activeSelf && routeMap != null)
        {
            if (closingMap == null) closingMap = StartCoroutine(CloseMapRoutine());
            return;
        }
        modal.gameObject.SetActive(false);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    private IEnumerator CloseMapRoutine()
    {
        yield return routeMap.Close();
        modal.gameObject.SetActive(false); EventSystem.current?.SetSelectedGameObject(null); closingMap = null;
    }

    public void ShowBasicRecipes()
    {
        ShowRecipes(false);
    }

    public void ShowAdditiveRecipes()
    {
        ShowRecipes(true);
    }

    private void ShowRecipes(bool withAdditives)
    {
        withAdditives=false; // 두 재료 조합 도감 하나로 통합한다.
        basicTab.color = withAdditives ? inactiveTabColor : activeTabColor;
        additiveTab.color = withAdditives ? activeTabColor : inactiveTabColor;
        if (potionGallery != null) { potionGallery.Show(withAdditives,battle); return; }
        codexText.text = withAdditives ? additiveRecipes ?? (additiveRecipes = BuildRecipeList(true)) : basicRecipes ?? (basicRecipes = BuildRecipeList(false));
        codexScroll.StopMovement();Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(codexText.rectTransform);codexScroll.verticalNormalizedPosition = 1f;
    }

    private static string BuildRecipeList(bool withAdditives)
    {
        StringBuilder text = new StringBuilder();
        string[] bases = IngredientCatalog.BaseIngredients;
        for (int i = 0; i < bases.Length; i++)
        {
            for (int j = i; j < bases.Length; j++)
            {
                List<string> ingredients = new List<string> { bases[i], bases[j] };
                if (!withAdditives)
                {
                    AppendRecipe(text, ingredients);
                    continue;
                }
                foreach (string additive in IngredientCatalog.Additives)
                {
                    ingredients.Add(additive);
                    AppendRecipe(text, ingredients);
                    ingredients.RemoveAt(2);
                }
            }
        }
        return text.ToString();
    }

    private static void AppendRecipe(StringBuilder text, List<string> ingredients)
    {
        PotionData potion = PotionRecipes.Create(ingredients);
        if (potion == null) return;
        text.Append("<color=#DCBC80><b>");
        for (int i = 0; i < ingredients.Count; i++)
        {
            if (i > 0) text.Append(" + ");
            text.Append(IngredientCatalog.DisplayName(ingredients[i]));
        }
        text.AppendLine("</b></color>");
        text.AppendLine(PotionEffects.Describe(potion)).AppendLine();
    }
}
