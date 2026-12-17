using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 모든 시각 요소는 Exploration 씬의 Canvas에 저장하고 여기서는 동작만 연결한다.
public class ForestExplorationUI : MonoBehaviour
{
    [Header("상단 상태와 장소")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text[] roundMarkers;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text feedbackText;
    [Header("숲 탐험 지도")]
    [SerializeField] private GameObject pathsRoot;
    [SerializeField] private ForestRouteChoice[] routeChoices;
    [SerializeField] private ForestTrailGraphic trails;
    [Header("장소와 보상")]
    [SerializeField] private GameObject siteRoot;
    [SerializeField] private TMP_Text siteTitle;
    [SerializeField] private TMP_Text siteDescription;
    [SerializeField] private Button[] actionButtons;
    [SerializeField] private TMP_Text[] actionLabels;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueLabel;
    [Header("저장과 탐험 기록")]
    [SerializeField] private Button saveButton;
    [SerializeField] private Button titleButton;
    [SerializeField] private Button journalButton;
    [SerializeField] private GameObject journalRoot;
    [SerializeField] private TMP_Text journalText;
    [SerializeField] private ForestMapUI journalMap;
    [SerializeField] private Button closeJournalButton;
    [Header("안개 전환")]
    [SerializeField] private CanvasGroup mist;
    [SerializeField, Min(.01f)] private float mistDuration = .35f;
    [Header("도형 가로 지도")]
    [SerializeField] private HorizontalForestMapUI routeMap;
    [SerializeField] private HorizontalForestMapUI journalGraph;
    [Header("유물 보상과 차 끓이기")]
    [SerializeField] private RelicRewardUI relicRewards;
    [SerializeField] private TeaBrewingUI teaUI;
    [SerializeField] private AltarOfferingUI offeringUI;
    [SerializeField] private TMP_Text runSummaryText;
    [SerializeField] private MapMerchantUI merchantUI;
    [Header("재료 보상 이미지 카드")]
    [SerializeField] private MaterialRewardUI materialRewards;
    [Header("이미지 상단과 선택지")]
    [SerializeField] private ExplorationHeaderUI imageHeader;
    [SerializeField] private ExplorationChoiceUI[] imageChoices;
    [SerializeField]private CatalystLoadoutUI catalystsUI;
    public BattleHudUI menuHud;
    public PauseMenuController pauseMenu;
    public bool CanOpenMenu => CanUseHotkeys && !IsJournalOpen && !RelicCollectionUI.AnyOpen && !(menuHud!=null&&menuHud.IsPanelOpen) && !(pauseMenu!=null&&pauseMenu.IsPaused);
    private bool busy;
    public bool IsJournalOpen=>journalRoot!=null&&journalRoot.activeSelf;
    public bool CanUseHotkeys=>!(pauseMenu!=null&&pauseMenu.IsPaused)&&!(catalystsUI!=null&&catalystsUI.IsOpen)&&!(offeringUI!=null&&offeringUI.IsOpen)&&!(teaUI!=null&&teaUI.panel.activeSelf)&&!busy&&!SceneTransition.IsTransitioning&&(routeMap==null||!routeMap.IsAnimating)&&(journalGraph==null||!journalGraph.IsAnimating);
    public bool ToggleJournalHotkey(){if(!CanUseHotkeys)return false;if(IsJournalOpen)CloseJournal();else OpenJournal();return true;}
    private GameSaveData Data => GameSession.CurrentSave;

    private void Awake()
    {
        for (int i = 0; i < actionButtons.Length; i++) { int index = i; actionButtons[i].onClick.AddListener(() => Act(index)); }
        continueButton.onClick.AddListener(Continue);
        saveButton.onClick.AddListener(SaveGame); titleButton.onClick.AddListener(ReturnToTitle);
        journalButton.onClick.AddListener(OpenJournal); closeJournalButton.onClick.AddListener(CloseJournal);
        journalRoot.SetActive(false); mist.blocksRaycasts = false; mist.interactable = false;
    }
    private void Start()
    {
        if (!ForestJourney.HasRun(Data))
        {
            GameSaveData preview = Data == null ? new GameSaveData() : ForestJourney.Copy(Data);
            ForestJourney.Start(preview, Guid.NewGuid().GetHashCode());
            GameSession.SelectSave(GameSession.SlotNumber, preview);
        }
        Refresh(); StartCoroutine(Reveal());
    }
    private void Update()
    {
        if(ControlBindingsUI.BlocksGameplayInput||Keyboard.current==null||!Keyboard.current.escapeKey.wasPressedThisFrame)return;
        if(pauseMenu!=null&&pauseMenu.IsPaused){pauseMenu.HandleEscape();return;}
        if(menuHud!=null&&menuHud.IsPanelOpen){menuHud.ClosePanel();return;}
        if(RelicCollectionUI.AnyOpen){RelicCollectionUI.Current.Close();return;}
        if(catalystsUI!=null&&catalystsUI.IsOpen){catalystsUI.Close();return;}
        if(offeringUI!=null&&offeringUI.IsOpen){offeringUI.Close();return;}
        if(teaUI!=null&&teaUI.panel.activeSelf){teaUI.Close();return;}
        if(journalRoot.activeSelf){CloseJournal();return;}
        pauseMenu?.OpenPauseMenu();
    }
    private IEnumerator Reveal()
    { busy = true; yield return FadeMist(.8f, 0f); busy = false; }
    private IEnumerator FadeMist(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < mistDuration) { elapsed += Time.unscaledDeltaTime; mist.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, elapsed / mistDuration)); yield return null; }
        mist.alpha = to;
    }
    public void Describe(ForestPath path)
    {
        if (path == null || busy || journalRoot.activeSelf) return;
        descriptionText.text = path.clue + "\n" + path.terrain + " · 발견하기 쉬운 재료: " + IngredientCatalog.DisplayName(path.ingredient);
    }
    public void ChoosePath(int pathId)
    {
        if (busy || journalRoot.activeSelf || SceneTransition.IsTransitioning || routeMap != null && routeMap.IsAnimating) return;
        GameSaveData next = ForestJourney.Copy(Data);
        if (!ForestJourney.ChoosePath(next, pathId)) return;
        if (ForestJourney.IsActiveBattle(next) && !Application.CanStreamedLevelBeLoaded(ForestJourney.BattleScene))
        { feedbackText.text = "BattleTest 씬이 Scene List에 없습니다."; return; }
        StartCoroutine(Travel(next));
    }
    private IEnumerator Travel(GameSaveData next)
    {
        busy = true;
        if (routeMap != null) yield return routeMap.Close();
        yield return FadeMist(0f, .9f);
        if (!ForestJourney.Commit(next, out string message))
        { feedbackText.text = message; if (routeMap != null) routeMap.Open(); yield return FadeMist(.9f, 0f); busy = false; yield break; }
        if (ForestJourney.IsActiveBattle(next))
        {
            if (SceneTransition.LoadScene(ForestJourney.BattleScene, TravelFailed)) yield break;
            TravelFailed(); yield break;
        }
        Refresh(); yield return FadeMist(.9f, 0f); busy = false;
    }
    private void TravelFailed()
    { busy = false; mist.alpha = 0f; Refresh(); feedbackText.text = "이동하지 못했습니다. 전투로 출발 버튼을 다시 눌러주세요."; }

    public void Act(int index)
    {
        if (busy || journalRoot.activeSelf) return;
        var active = Data.forestRun;
        if(active.phase==ForestPhase.Encounter&&active.eventState?.id=="altar"&&index==0){if(offeringUI!=null&&ForestEvents.CanChoose(Data,0))offeringUI.Open();return;}
        if (active.phase == ForestPhase.Encounter &&
            (active.activePath?.kind == ForestNodeKind.Rest && index == 2 || active.eventState?.id == "tea" && index == 0))
        { if (teaUI != null) teaUI.Open(); return; }
        string offered=index>=0&&active.offers!=null&&index<active.offers.Length?active.offers[index]:null;
        if(CatalystCatalog.NeedsReplacement(active,offered)&&catalystsUI!=null){catalystsUI.OpenReplacement(offered,oldId=>CompleteAct(index,oldId,offered));return;}
        CompleteAct(index,null,offered);
    }
    private bool CompleteAct(int index,string replacement,string expected)
    {
        if(busy||journalRoot.activeSelf)return false;
        var next = ForestJourney.Copy(Data); var run = next.forestRun;
        if(CatalystCatalog.Find(expected)!=null&&(run.offers==null||index<0||index>=run.offers.Length||run.offers[index]!=expected))return false;
        bool changed = run.phase == ForestPhase.Reward ? ForestJourney.ClaimReward(next, index,replacement)
            : run.activePath?.kind == ForestNodeKind.Merchant ? ForestJourney.Buy(next, index,replacement)
            : ForestJourney.ResolveSite(next, index);
        if (!changed) return false;
        bool coinSound = next.coins > Data.coins || run.activePath?.kind == ForestNodeKind.Merchant && next.coins < Data.coins;
        if (coinSound) GameAudioPlayer.Emit(GameSfx.Coin);
        if (ForestJourney.Commit(next, out string message))
        {
            if(catalystsUI!=null)catalystsUI.Close();Refresh();feedbackText.text=message;return true;
        }
        feedbackText.text = message;return false;
    }
    public void BrewTea(string ingredient)
    {
        if (busy || journalRoot.activeSelf) return;
        var next = ForestJourney.Copy(Data);
        if (!TeaBrewing.Brew(next, ingredient, out string result)) { feedbackText.text = result; return; }
        if (ForestJourney.Commit(next, out string message)) { teaUI.Close(); Refresh(); }
        else feedbackText.text = message;
    }
    public void Continue()
    {
        if (busy || journalRoot.activeSelf || SceneTransition.IsTransitioning) return;
        var next = ForestJourney.Copy(Data); var run = next.forestRun;
        if (run.phase == ForestPhase.Cleared) { ReturnToTitle(); return; }
        if (ForestJourney.IsActiveBattle(next))
        { busy = SceneTransition.LoadScene(ForestJourney.BattleScene, TravelFailed); return; }
        bool changed = run.phase == ForestPhase.Reward ? ForestJourney.ClaimReward(next, -1)
            : ForestJourney.ResolveSite(next, -1);
        if (!changed) return;
        if (ForestJourney.Commit(next, out string message))
        {
            if (ForestJourney.IsActiveBattle(next))
            {
                busy = SceneTransition.LoadScene(ForestJourney.BattleScene, TravelFailed);
                if (!busy) TravelFailed();
                return;
            }
            Refresh();
        }
        feedbackText.text = message;
    }
    public void SaveGame()
    {
        if (busy || SceneTransition.IsTransitioning) return;
        if (GameSession.SlotNumber < 1 || GameSession.SlotNumber > 3)
        { feedbackText.text = "타이틀에서 저장 슬롯을 선택하면 진행을 저장할 수 있습니다."; return; }
        ForestJourney.Commit(ForestJourney.Copy(Data), out string message); feedbackText.text = message;
    }
    public void ReturnToTitle()
    {
        if (busy || SceneTransition.IsTransitioning) return;
        if (!Application.CanStreamedLevelBeLoaded("Title")) { feedbackText.text = "Title 씬을 찾지 못했습니다."; return; }
        if (!ForestJourney.Commit(ForestJourney.Copy(Data), out string message)) { feedbackText.text = message; return; }
        busy = SceneTransition.LoadScene("Title", () => busy = false);
    }
    public void OpenJournal()
    {
        if (busy) return;
        if (journalGraph != null) journalGraph.Show(Data.forestRun, false);
        else if (journalMap != null) journalMap.Refresh(Data.forestRun);
        journalRoot.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(closeJournalButton.gameObject);
    }
    public void CloseJournal()
    {
        if (busy || !journalRoot.activeSelf) return;
        StartCoroutine(CloseJournalRoutine());
    }
    private IEnumerator CloseJournalRoutine()
    {
        busy = true;
        if (journalGraph != null) yield return journalGraph.Close();
        journalRoot.SetActive(false); EventSystem.current?.SetSelectedGameObject(null); busy = false;
    }

    public void Refresh()
    {
        ForestRunData r = Data.forestRun;
        ForestEvents.Upgrade(r); RelicCatalog.EnsureReward(r); ForestJourney.EnsureMaterialRewards(r);
        if (merchantUI != null) merchantUI.Hide();
        if (relicRewards != null) relicRewards.Hide();
        if (materialRewards != null) materialRewards.Hide();
        if (runSummaryText != null) runSummaryText.gameObject.SetActive(false);
        siteDescription.gameObject.SetActive(true);
        int round = Math.Min(ForestJourney.RoundsFor(r), r.completedRounds + 1);
        statusText.text = "체력 " + Data.playerHP + " / " + Data.playerMaxHP + "     코인 " + Data.coins + "     전체 재료 " + (Data.bagTokens?.Length ?? 0);
        if (imageHeader != null) imageHeader.Refresh(Data);
        locationText.text = "안개숲 · " + (r.phase == ForestPhase.Paths || r.phase == ForestPhase.Cleared
            ? r.completedRounds == 0 ? "숲 입구" : "숲 탐험 지도" : r.activePath.title)+" · "+DifficultyRules.Name(DifficultyRules.ModeOf(Data));
        progressText.text = r.phase == ForestPhase.Cleared ? "첫 구역 탐험 완료" : "탐험 " + round + " / " + ForestJourney.RoundsFor(r);
        for (int i = 0; i < roundMarkers.Length; i++)
        {
            roundMarkers[i].text = (i + 1).ToString();
            roundMarkers[i].color = i < r.completedRounds ? new Color32(220, 188, 128, 255)
                : i == r.completedRounds ? Color.white : new Color32(114, 137, 143, 255);
        }
        bool paths = r.phase == ForestPhase.Paths;
        pathsRoot.SetActive(paths); siteRoot.SetActive(!paths);
        foreach (Button b in actionButtons) b.gameObject.SetActive(false);
        continueButton.gameObject.SetActive(false);
        feedbackText.text = "길과 보상 선택 시 진행을 자동으로 저장합니다.";
        if (paths)
        {
            if (r.paths == null || r.paths.Length == 0) r.paths = ForestJourney.MakePaths(r);
            if (routeMap != null)
            {
                routeMap.Show(r, true, ChoosePath, Describe);
                descriptionText.text = "연결된 다음 장소를 선택해 오른쪽 보스까지 탐험하세요.";
                return;
            }
            trails.SetRoutes(r.paths.Length);
            for (int i = 0; i < routeChoices.Length; i++)
            {
                bool visible = i < r.paths.Length;
                routeChoices[i].gameObject.SetActive(visible);
                if (visible) routeChoices[i].Bind(this, r.paths[i], i, r.paths.Length);
            }
            descriptionText.text = "길 위에 마우스를 올려 흔적을 살펴보세요.\n길을 선택하면 다음 장소로 전진합니다.";
            return;
        }
        descriptionText.text = "";
        if (r.phase == ForestPhase.Cleared)
        {
            siteTitle.text = "첫 번째 구역 클리어";
            if (runSummaryText != null)
            { siteDescription.gameObject.SetActive(false); runSummaryText.gameObject.SetActive(true); runSummaryText.text = RunProgressTracker.Summary(Data); }
            else siteDescription.text = RunProgressTracker.Summary(Data);
            ShowContinue("타이틀로 돌아가기"); return;
        }
        ForestPath p = r.activePath;
        if (p == null) { siteTitle.text = "진행 정보를 확인해주세요"; siteDescription.text = "탐험 장소가 없습니다."; return; }
        siteTitle.text = r.phase == ForestPhase.Reward ? "전투 보상" : p.title;
        if (r.phase == ForestPhase.Reward)
        {
            if(r.catalystReward){siteTitle.text="촉매제 선택";siteDescription.text="촉매제 하나를 고르세요.";if(materialRewards!=null)materialRewards.Show(r.offers);ShowContinue("받지 않고 계속");return;}
            if (r.relicReward && relicRewards != null)
            {
                siteTitle.text = "정예 전투 보상 · 유물 선택";
                siteDescription.gameObject.SetActive(false); relicRewards.Show(r.offers);
                ShowContinue("유물을 받지 않고 계속"); return;
            }
            siteDescription.text = p.title + "에서 승리했습니다.\n" + p.coinReward + "코인을 받았습니다. 재료 한 종류를 골라 1개를 받으세요.";
            if (materialRewards != null) materialRewards.Show(r.offers);
            else for (int i = 0; i < actionButtons.Length && i < r.offers.Length; i++) ShowAction(i, IngredientCatalog.DisplayName(r.offers[i]) + "\n" + ForestJourney.RewardAmount(r.offers[i]) + "개 추가", true);
            ShowContinue("재료를 받지 않고 계속"); return;
        }
        switch (p.kind)
        {
            case ForestNodeKind.Forage:
            case ForestNodeKind.Event:
                ForestEvents.Prepare(Data);
                var eventView = ForestEvents.View(Data);
                siteTitle.text = eventView.title;
                siteDescription.text = eventView.description;
                for (int i = 0; i < eventView.choices.Length && i < actionButtons.Length; i++)
                    ShowAction(i, eventView.choices[i], ForestEvents.CanChoose(Data, i));
                var eventState = r.eventState;
                ShowContinue(eventState.resolved ? eventState.startsBattle ? "기습 전투로" : "결과 확인 · 다음 길로" : "지나가기");
                feedbackText.text = eventState.resolved ? "선택 결과를 저장했습니다. 다음 버튼으로 계속하세요." : "확률과 비용을 확인하고 선택하세요. 결과는 저장 후에도 유지됩니다.";
                break;
            case ForestNodeKind.Merchant:
                ForestMerchant.Prepare(Data);
                if (merchantUI != null) { siteRoot.SetActive(false); merchantUI.Show(this, Data); }
                else {
                    siteDescription.text = "방호석 곁에 수집상의 수레가 서 있습니다.";
                    for (int i = 0; i < actionButtons.Length && i < r.offers.Length; i++) ShowAction(i, IngredientCatalog.DisplayName(r.offers[i]) + "\n" + (r.bought[i] ? "구매 완료" : ForestMerchant.Price(Data,i) + "코인"), !r.bought[i] && Data.coins >= ForestMerchant.Price(Data,i));
                    ShowContinue("수집상의 야영지를 떠나기");
                }
                break;
            case ForestNodeKind.Rest:
                if (r.siteResolved)
                { siteDescription.text = TeaBrewing.CleanDescription(r.siteResult); ShowContinue("차를 마셨습니다 · 다음 길로"); break; }
                siteDescription.text = p.round == ForestJourney.RoundsFor(r) - 1 ? "돌문 앞 야영지에서 잠시 숨을 고릅니다.\n체력을 회복하거나 보스전에 쓸 재료를 챙길 수 있습니다." : "숲속 야영지에서 잠시 숨을 고릅니다.\n체력을 회복하거나 다음 탐험에 쓸 재료를 챙길 수 있습니다.";
                ShowAction(0, "쉬어가기\n최대 체력의 30% 회복", Data.playerHP < Data.playerMaxHP);
                ShowAction(1, "재료 보충\n무작위 재료 1개 획득", true);
                ShowAction(2, "차 끓이기\n보유 재료 1개로 강화", TeaBrewing.CanAny(Data)); break;
            default:
                siteDescription.text = p.clue + "\n준비된 전투로 출발할 수 있습니다."; ShowContinue("전투로 출발"); break;
        }
    }
    private void ShowAction(int index, string text, bool enabled)
    { actionLabels[index].text = text; actionButtons[index].gameObject.SetActive(true); actionButtons[index].interactable = enabled;
      if (imageChoices != null && index < imageChoices.Length && imageChoices[index] != null) imageChoices[index].Show(Data, index, text); }
    private void ShowContinue(string text)
    { continueButton.gameObject.SetActive(true); continueButton.interactable = true; continueLabel.text = text; }
}

