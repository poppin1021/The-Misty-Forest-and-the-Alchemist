public partial class BagController
{
    public bool ToggleBagHotkey(){if(bagPanel.activeSelf){ToggleBagPanel();return !bagPanel.activeSelf;}if(!CanOpenBattleMenu())return false;ToggleBagPanel();return bagPanel.activeSelf;}
    public bool EndTurnHotkey(){if(!CanDragTokens()||!TutorialAllowsEnd())return false;EndTurn();return isEnemyTurn;}
    public bool CraftHotkey(){if(!CanDragTokens()||!CanCraftPotion())return false;CraftPotion();return isPotionFlying;}
}
