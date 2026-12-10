using System;
using TMPro;
using UnityEngine;

public class TutorialDirector : MonoBehaviour
{
    [Header("Canvas 안내 연결")]
    [SerializeField] private TutorialGuideUI guide;
    [SerializeField] private TutorialGuideUI shopFreeGuide;
    [SerializeField] private PreparationController shop;
    [SerializeField] private BagController battle;
    [SerializeField] private RectTransform endTurn;
    [SerializeField] private GameObject ordinaryGuide;
    [Header("상점 안내 문구")]
    [SerializeField] private TutorialPage[] shopPages={
        new TutorialPage("숲으로 떠날 준비","여기서 산 재료가 탐험 내내 사용할 가방 구성이 됩니다. 재료 두 개를 섞어 물약을 만드세요.","다음을 눌러 재료를 살펴보세요."),
        new TutorialPage("재료가 하는 일","홍등열매는 공격, 갑각잎은 방어, 새살꽃은 회복, 바람씨앗은 추가 추출에 사용합니다.","홍등열매 카드에 마우스를 올려 효과와 대표 조합을 확인한 뒤 다음을 누르세요."),
        new TutorialPage("첫 공격 재료","홍등열매와 갑각잎으로 돌격 물약을 만들면 적에게 피해를 주면서 자신을 보호할 수 있습니다.","홍등열매의 +를 눌러 한 개 이상 담아주세요."),
        new TutorialPage("방어 재료도 준비","갑각잎을 섞으면 방어도를 얻습니다. 숲 입구에서 두 재료를 함께 사용해볼 거예요.","갑각잎의 +를 눌러 한 개 이상 담아주세요."),
        new TutorialPage("코인과 구매 수량","시작 예산은 100코인입니다. +와 -로 장바구니 수량을 조절하세요. 출발할 때만 구매가 확정됩니다.","남은 코인과 각 카드의 가격·남은 재고를 확인하세요."),
        new TutorialPage("오늘의 숲 소식","풍작이면 가격이 내려가고 구매 한도가 늘어납니다. 공급이 부족하면 더 비싸지고 살 수 있는 수도 줄어요.","이번 탐험의 소식을 확인하세요. 이어하기로 가격이 다시 바뀌지는 않습니다."),
        new TutorialPage("재료 두 개로 조합","재료는 모두 두 개씩 조합합니다. 같은 재료 두 개도 함께 넣을 수 있습니다.","지금은 홍등열매와 갑각잎 조합부터 익혀도 충분합니다."),
        new TutorialPage("나머지는 자유롭게 구매","홍등열매와 갑각잎을 한 개 이상씩 남기고 재료를 총 다섯 개 이상 담으세요. 선택한 재료는 매 턴 다시 꺼내 씁니다.","가방 구성을 정했다면 출발 버튼을 누르세요. 코인을 전부 쓸 필요는 없습니다.")
    };
    [Header("숲 입구 안내 문구")]
    [SerializeField] private TutorialPage[] battlePages=DefaultBattlePages();
    public static TutorialPage[] DefaultBattlePages()=>new[]{
        new TutorialPage("첫 물약 만들기","재료 두 개를 섞어 물약을 만듭니다.","다음을 눌러 시작하세요."),
        new TutorialPage("홍등열매 넣기","재료를 누르거나 가마솥으로 드래그하세요.","홍등열매를 가마솥에 넣으세요."),
        new TutorialPage("갑각잎 섞기","조합 안내의 물약을 눌러 재료를 자동으로 넣을 수도 있어요.","갑각잎을 가마솥에 넣으세요."),
        new TutorialPage("돌격 물약 제조","피해 6과 방어도 4를 얻습니다.","제조를 누르세요."),
        new TutorialPage("적의 공격 예고","적은 피해 4로 공격합니다. 방어도 4로 모두 막을 수 있어요.","공격 예고를 확인하고 다음을 누르세요."),
        new TutorialPage("턴 종료","내 턴이 끝나면 적이 예고한 행동을 합니다.","턴 종료를 누르세요."),
        new TutorialPage("적의 행동","공격과 방어 결과를 지켜보세요.","곧 다음 내 턴이 시작됩니다."),
        new TutorialPage("같은 재료는 더 강하게","같은 재료를 넣으면 물약이 더욱 강해집니다.", "")
    };
    private string lastCheckpoint="";
    private float retrySaveAt;
    public bool IsLeaving{get;private set;}
    // 상점 안내는 모든 단계에서 Canvas의 하단 안내창을 함께 사용한다.
    private TutorialGuideUI CurrentGuide => shop!=null&&shopFreeGuide!=null?shopFreeGuide:guide;
    private void Awake(){guide.Next+=Next;guide.Skip+=Skip;if(shopFreeGuide!=null){shopFreeGuide.Next+=Next;shopFreeGuide.Skip+=Skip;}}
    private void OnDestroy(){if(guide!=null){guide.Next-=Next;guide.Skip-=Skip;}if(shopFreeGuide!=null){shopFreeGuide.Next-=Next;shopFreeGuide.Skip-=Skip;}}
    private void HideGuides(){guide.Hide();if(shopFreeGuide!=null)shopFreeGuide.Hide();}
    private void Update()
    {
        var d=GameSession.CurrentSave;
        bool active=shop!=null?TutorialFlow.IsShop(d):TutorialFlow.IsBattle(d);
        if(ordinaryGuide!=null)ordinaryGuide.SetActive(!active);
        if(!active||IsLeaving||shop!=null&&PreparationSettingsUI.AnyOpen||(battle!=null&&(!battle.TutorialStable&&d?.tutorial?.battleStep!=6||battle.TutorialPaused)))
        {HideGuides();return;}
        if(shop!=null)
        {
            if(!shop.TutorialReady){HideGuides();return;}
            int s=Mathf.Clamp(d.tutorial.shopStep,0,shopPages.Length-1);
            // 삭제된 재료 설명 확인 단계에 저장된 슬롯도 구매 안내로 이어간다.
            if(s==1){SetShopStep(2);return;}
            if(s==2&&shop.TutorialCount(0)>0||s==3&&shop.TutorialCount(1)>0){SetShopStep(s+1);return;}
            bool next=s!=2&&s!=3&&s!=7;
            RectTransform focus=s==0?shop.TutorialList:s<=3?shop.TutorialPlus(s==3?1:0):s==4?shop.TutorialCoins:s==5?shop.TutorialNews:s==6?shop.TutorialCard(0):shop.TutorialDepart;
            var selected=CurrentGuide;if(selected!=guide)guide.Hide();else if(shopFreeGuide!=null)shopFreeGuide.Hide();
            selected.Show(shopPages[s],"상점 "+(s==0?1:s)+" / 7",focus,next,true,true,s==7?shop.TutorialPrompt:null,shade:s!=7,showSkip:s!=7);
        }
        else
        {
            int s=Mathf.Clamp(d.tutorial.battleStep,0,battlePages.Length-1);
            if(s==6&&battle.TutorialTurn>=2&&battle.TutorialStable){d.tutorial.battleStep=7;s=7;battle.RefreshTutorialControls();}
            RectTransform focus=s==1?battle.TutorialIngredient("홍등열매"):s==2?battle.TutorialIngredient("갑각잎"):s==3?battle.TutorialCraft:s==4?battle.TutorialIntent:s==5?endTurn:null;
            if(d.tutorial.battleTipDismissed)guide.Hide();
            else guide.Show(battlePages[s],"숲 입구 "+(s+1)+" / 8",focus,s==0||s==4,battle.TutorialStable,battle.TutorialStable,shade:s==1||s==2||s==3||s==5,showSkip:s!=TutorialFlow.BattleFreeStep);
            if(battle.TutorialStable&&Time.unscaledTime>=retrySaveAt)
            {
                string key=CheckpointKey();
                if(key!=lastCheckpoint)
                {
                    if(battle.SaveTutorialCheckpoint(out string error))lastCheckpoint=key;
                    else{guide.Error(error);retrySaveAt=Time.unscaledTime+3f;}
                }
            }
        }
    }
    private string CheckpointKey()
    {
        // 실제 손패·가마솥·체력까지 비교해서 재료를 되돌린 상태도 저장한다.
        return battle.TutorialCheckpointKey();
    }
    private void Next()
    {
        var d=GameSession.CurrentSave;if(IsLeaving||!TutorialFlow.Active(d))return;
        if(shop!=null)
        {
            int s=d.tutorial.shopStep;
            if(s==2||s==3||s>=7)return;
            SetShopStep(s<=1?2:s+1);
        }
        else if(battle.TutorialStable)
        {
            if(d.tutorial.battleStep==0)d.tutorial.battleStep=1;
            else if(d.tutorial.battleStep==4)d.tutorial.battleStep=5;
            battle.RefreshTutorialControls();
        }
    }
    private void SetShopStep(int step)
    {
        var next=ForestJourney.Copy(GameSession.CurrentSave);next.tutorial.shopStep=step;
        if(!shop.SaveTutorialState(next,out string error))CurrentGuide.Error(error);
    }
    public void IngredientInspected(int index)
    {
        if(index!=0||!TutorialFlow.IsShop(GameSession.CurrentSave)||GameSession.CurrentSave.tutorial.inspectedBerry)return;
        var next=ForestJourney.Copy(GameSession.CurrentSave);next.tutorial.inspectedBerry=true;
        if(!shop.SaveTutorialState(next,out string error))CurrentGuide.Error(error);
    }
    private void Skip()
    {
        if(IsLeaving||shop!=null&&GameSession.CurrentSave?.tutorial?.shopStep>=TutorialFlow.ShopFreeStep)return;
        var next=ForestJourney.Copy(GameSession.CurrentSave);
        if(shop!=null)
        {
            TutorialFlow.SkipShop(next);
            if(!shop.SaveTutorialState(next,out string error))CurrentGuide.Error(error);
        }
        else
        {
            if(!battle.TutorialStable||!TutorialFlow.SkipBattle(next))return;
            if(!ForestJourney.Commit(next,out string error)){guide.Error(error);return;}
            IsLeaving=true;guide.Hide();
            if(!SceneTransition.LoadScene(ForestJourney.Scene,()=>IsLeaving=false))IsLeaving=false;
        }
    }
}

