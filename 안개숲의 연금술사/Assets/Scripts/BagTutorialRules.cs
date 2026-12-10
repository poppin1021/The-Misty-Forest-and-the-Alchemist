using UnityEngine;

public partial class BagController
{
    [Header("Canvas 튜토리얼")]
    [SerializeField] private TutorialDirector tutorialDirector;
    internal bool TutorialStable=>!isBattleOver&&!isPotionFlying&&!isEnemyTurn&&!isChoosingToken&&!isTurnAnnouncing&&enemyHP>0&&playerHP>0;
    internal bool TutorialPaused=>isPaused||(battleHud!=null&&battleHud.IsPanelOpen)||bagPanel.activeSelf||RelicCollectionUI.AnyOpen;
    internal int TutorialTurn=>turnNumber;
    internal int TutorialCauldronCount=>cauldronTokens.Count;
    internal bool TutorialHasBerry=>cauldronTokens.Contains("홍등열매");
    internal bool TutorialHasLeaf=>cauldronTokens.Contains("갑각잎");
    internal RectTransform TutorialHand=>handArea as RectTransform;
    internal RectTransform TutorialIngredient(string name) { int index=handTokens.IndexOf(name);var buttons=handArea.GetComponentsInChildren<TokenDragHandler>();return index>=0&&index<buttons.Length?buttons[index].transform as RectTransform:TutorialHand; }
    internal RectTransform TutorialCauldron=>cauldronArea.parent as RectTransform;
    internal RectTransform TutorialRecipe=>recipeScrollView!=null?recipeScrollView.transform.parent as RectTransform:recipeText.transform.parent as RectTransform;
    internal RectTransform TutorialCraft=>craftButton.transform as RectTransform;
    internal RectTransform TutorialIntent=>enemyIntentUI.transform as RectTransform;
    internal void RefreshTutorialControls(){RefreshHandUI();}
    private bool TutorialAllowsMove(string token,bool returning)
    {
        if(!TutorialFlow.IsBattle(GameSession.CurrentSave))return true;
        int step=GameSession.CurrentSave.tutorial.battleStep;
        if(step>=TutorialFlow.BattleFreeStep)return true;
        if(step<1||step>3)return false;
        if(returning)return true;
        return step==1?token=="홍등열매":step==2&&token=="갑각잎";
    }
    private bool TutorialAllowsCraft()=>!TutorialFlow.IsBattle(GameSession.CurrentSave)
        ||GameSession.CurrentSave.tutorial.battleStep>=TutorialFlow.BattleFreeStep
        ||GameSession.CurrentSave.tutorial.battleStep==3&&cauldronTokens.Count==2&&TutorialHasBerry&&TutorialHasLeaf;
    private bool TutorialAllowsEnd()=>!TutorialFlow.IsBattle(GameSession.CurrentSave)
        ||GameSession.CurrentSave.tutorial.battleStep==5||GameSession.CurrentSave.tutorial.battleStep>=TutorialFlow.BattleFreeStep;
    private void TutorialIngredientsChanged()
    {
        if(!TutorialFlow.IsBattle(GameSession.CurrentSave))return;
        var state=GameSession.CurrentSave.tutorial;
        if(state.battleStep>=1&&state.battleStep<=3)
            state.battleStep=TutorialHasBerry?(TutorialHasLeaf?3:2):1;
    }
    private void TutorialCrafted()
    {
        if(!TutorialFlow.IsBattle(GameSession.CurrentSave))return;
        var state=GameSession.CurrentSave.tutorial;
        if(state.battleStep==3)state.battleStep=4;
        else if(state.battleStep>=TutorialFlow.BattleFreeStep)state.battleTipDismissed=true;
    }
    private void TutorialTurnEnded()
    {if(TutorialFlow.IsBattle(GameSession.CurrentSave)&&GameSession.CurrentSave.tutorial.battleStep==5)GameSession.CurrentSave.tutorial.battleStep=6;}
    private void TutorialDrawOpening()
    {
        if(!TutorialFlow.IsBattle(GameSession.CurrentSave))return;
        // 구매한 두 재료를 먼저 꺼내고 나머지 손패만 무작위로 뽑는다.
        foreach(string ingredient in new[]{"홍등열매","갑각잎"})
        {int index=remainingTokens.IndexOf(ingredient);if(index<0)continue;handTokens.Add(remainingTokens[index]);remainingTokens.RemoveAt(index);}
    }
    internal bool SaveTutorialCheckpoint(out string message)
    {
        if(!TutorialFlow.IsBattle(GameSession.CurrentSave)||!TutorialStable){message="안전한 턴에 저장합니다.";return false;}
        return WriteBattleSave(out message);
    }
    internal string TutorialCheckpointKey()=>turnNumber+"/"+GameSession.CurrentSave?.tutorial?.battleStep+"/"+GameSession.CurrentSave?.tutorial?.battleTipDismissed+"/"+playerHP+"/"+enemyHP+"/"+playerArmor
        +"/"+JsonUtility.ToJson(combat)+"/"+string.Join(",",handTokens)+"/"+string.Join(",",cauldronTokens)+"/"+string.Join(",",remainingTokens);
    internal GameSaveData CreateTutorialVictoryData()
    {
        if(!TutorialFlow.IsBattle(GameSession.CurrentSave)||playerHP<=0||enemyHP>0)return null;
        var next=ForestJourney.Copy(GameSession.CurrentSave);
        next.playerMaxHP=playerMaxHP;next.bagTokens=(string[])bagTokens.Clone();
        return TutorialFlow.CompleteBattle(next,playerHP)?next:null;
    }
}
