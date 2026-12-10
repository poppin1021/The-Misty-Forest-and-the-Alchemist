using UnityEngine;

public partial class BagController
{
    private bool isCompassChoosing;
    public bool CompassPending=>turnNumber==1&&!combat.compassChoiceUsed&&!isBattleOver
        &&RelicCatalog.Has(GameSession.CurrentSave?.forestRun,"scout_compass")&&remainingTokens.Count>0;
    public bool CompassModalOpen=>isCompassChoosing&&isChoosingToken&&tokenChoiceUI!=null&&tokenChoiceUI.IsOpen;
    public bool CanEndTurnNow=>CanDragTokens()&&TutorialAllowsEnd()&&!CompassPending;
    public bool DismissCompassChoice()
    {
        if(!CompassModalOpen)return false;
        tokenChoiceUI.Hide();isChoosingToken=false;
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        RefreshHandUI();return true;
    }
    public bool ReopenCompassChoice()
    {
        if(!CompassPending||!CanOpenBattleMenu())return false;
        BeginCompassChoice();return CompassModalOpen;
    }
    private string preparedRefundIngredient;
    private void ReturnCraftedIngredient()
    {
        string ingredient=preparedRefundIngredient;preparedRefundIngredient=null;
        if(string.IsNullOrEmpty(ingredient)||combat.lastRefundTurn==turnNumber||!RelicCatalog.Has(GameSession.CurrentSave?.forestRun,"clear_mind_charm"))return;
        combat.lastRefundTurn=turnNumber;handTokens.Add(ingredient);
        ShowCombatFeedback(playerTarget,"정신 부적 · "+IngredientCatalog.DisplayName(ingredient)+" 반환",CombatFeedbackKind.Draw);
    }
    private string RefundPreview(System.Collections.Generic.IList<string> materials)
    {
        string ingredient=RelicCatalog.MatchingRefundIngredient(materials);
        if(ingredient==null||!RelicCatalog.Has(GameSession.CurrentSave?.forestRun,"clear_mind_charm"))return "";
        return combat.lastRefundTurn==turnNumber?"\n정신 부적 · 이번 턴 사용 완료":"\n정신 부적 · "+IngredientCatalog.DisplayName(ingredient)+" 1개 반환";
    }
    private void BeginCompassChoice()
    {
        if(turnNumber!=1||combat.compassChoiceUsed||!RelicCatalog.Has(GameSession.CurrentSave?.forestRun,"scout_compass")||isBattleOver)return;
        combat.relicChoiceVersion=1;
        if(remainingTokens.Count==0){combat.compassChoiceUsed=true;return;}
        isChoosingToken=true;isCompassChoosing=true;CloseBagPanel();
        if(tokenChoiceUI.Show(remainingTokens,GetTokenSprite,CompleteCompassChoice,"길잡이 나침반","재료 1개 선택 · 창을 닫아 손패를 볼 수 있습니다.")){
            if(battleHud!=null)battleHud.ShowProgress("길잡이 나침반 · 가져올 재료 선택");
        }else{isChoosingToken=false;isCompassChoosing=false;combat.compassChoiceUsed=true;}
        RefreshHandUI();
    }
    private void CompleteCompassChoice(string token)
    {
        if(!isCompassChoosing||!isChoosingToken||combat.compassChoiceUsed)return;
        int index=remainingTokens.IndexOf(token);
        isChoosingToken=false;isCompassChoosing=false;
        if(index<0){BeginCompassChoice();return;}
        handTokens.Add(remainingTokens[index]);remainingTokens.RemoveAt(index);combat.compassChoiceUsed=true;
        if(battleHud!=null)battleHud.ClearProgress();
        ShowCombatFeedback(playerTarget,"나침반 · "+IngredientCatalog.DisplayName(token)+" 선택",CombatFeedbackKind.Draw);
        RefreshHandUI();CheckBattleEnd();
    }
}
