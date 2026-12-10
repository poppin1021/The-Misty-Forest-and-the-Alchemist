using UnityEngine;

public partial class BagController
{
    private string pendingCatalyst;
    public string SelectedCatalyst=>combat.selectedCatalyst;
    public int CatalystTurn=>turnNumber;
    public int CatalystReadyTurn(string id)=>CatalystCatalog.ReadyTurn(combat,id);
    public bool CatalystReady(string id)=>CatalystCatalog.Ready(combat,id,turnNumber);
    public int CatalystCooldown(string id)=>CatalystCatalog.RemainingCooldown(combat,id,turnNumber);
    public bool CatalystUsedThisTurn=>combat.lastCatalystTurn==turnNumber;
    public bool ToggleCatalystSlot(int slot){var ids=GameSession.CurrentSave?.forestRun?.equippedCatalysts;return ids!=null&&slot>=0&&slot<ids.Length&&ToggleCatalyst(ids[slot]);}
    public bool CanSelectCatalyst(string id)
    {
        if(CatalystUsedThisTurn||!CanDragTokens()||TutorialFlow.IsBattle(GameSession.CurrentSave)||!CatalystCatalog.Equipped(GameSession.CurrentSave?.forestRun,id)||!CatalystReady(id))return false;
        var potion=PotionRecipes.Create(cauldronTokens);
        return potion==null||CatalystCatalog.Applies(id,potion,remainingTokens.Count,combat.poisonTurns);
    }
    public bool ToggleCatalyst(string id)
    {
        if(!CanDragTokens())return false;
        if(combat.selectedCatalyst==id){combat.selectedCatalyst=null;RefreshHandUI();return true;}
        if(!CanSelectCatalyst(id))return false;
        combat.selectedCatalyst=id;RefreshHandUI();return true;
    }
    private bool CanUseSelectedCatalyst(PotionData potion)
    {
        string id=combat.selectedCatalyst;if(string.IsNullOrEmpty(id))return true;
        return !CatalystUsedThisTurn&&CatalystCatalog.Equipped(GameSession.CurrentSave?.forestRun,id)&&CatalystReady(id)&&CatalystCatalog.Applies(id,potion,remainingTokens.Count,combat.poisonTurns);
    }
    private void CommitCatalyst()
    {
        pendingCatalyst=combat.selectedCatalyst;
        if(!string.IsNullOrEmpty(pendingCatalyst))CatalystCatalog.Consume(combat,pendingCatalyst,turnNumber);
        combat.selectedCatalyst=null;
    }
    private PotionData EffectivePotion(PotionData source,string catalyst)
        =>CatalystCatalog.Enhance(RelicCatalog.Enhance(PotionEffects.WithAfterheat(source,hasAfterheat),GameSession.CurrentSave?.forestRun),catalyst);
}
