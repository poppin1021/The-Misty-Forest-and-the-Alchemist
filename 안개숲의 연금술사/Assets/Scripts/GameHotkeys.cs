using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameHotkeys:MonoBehaviour
{
    public BagController battle;
    public BattleHudUI hud;
    public ForestExplorationUI exploration;
    public RelicCollectionUI relics;
    public TeaBrewingUI tea;
    public static bool IsTyping()
    {
        var selected=EventSystem.current?.currentSelectedGameObject;if(selected==null)return false;
        var tmp=selected.GetComponentInParent<TMP_InputField>();if(tmp!=null&&tmp.isFocused)return true;
        var input=selected.GetComponentInParent<InputField>();if(input!=null&&input.isFocused)return true;
        var drop=selected.GetComponentInParent<TMP_Dropdown>();return drop!=null&&drop.IsExpanded;
    }
    bool Available=>!SceneTransition.IsTransitioning&&!ControlBindingsUI.BlocksGameplayInput&&!IsTyping()&&Time.timeScale>0;
    void Update(){if(!Available)return;foreach(var action in GameKeyBindings.All)if(GameKeyBindings.Pressed(action)){TryExecute(action);break;}}
    public bool TryExecute(GameHotkey action)
    {
        if(!Available)return false;
        if(exploration!=null&&(!exploration.CanUseHotkeys||tea!=null&&tea.panel.activeInHierarchy))return false;
        if(action==GameHotkey.Relics&&relics!=null){if(relics.panel.activeSelf){relics.Close();return true;}if(exploration!=null&&(exploration.IsJournalOpen||hud!=null&&hud.IsPanelOpen))return false;relics.Open();return relics.panel.activeSelf;}
        if(action==GameHotkey.Map&&exploration!=null){if(RelicCollectionUI.AnyOpen||hud!=null&&hud.IsPanelOpen)return false;return exploration.ToggleJournalHotkey();}
        if(exploration!=null&&(action==GameHotkey.Pouch||action==GameHotkey.Codex)){if(exploration.IsJournalOpen||RelicCollectionUI.AnyOpen)return false;return hud!=null&&hud.ToggleHotkeyPage(action);}
        if(battle==null)return false;
        switch(action){case GameHotkey.Map:case GameHotkey.Pouch:case GameHotkey.Codex:return hud!=null&&hud.ToggleHotkeyPage(action);case GameHotkey.Bag:return battle.ToggleBagHotkey();case GameHotkey.EndTurn:return battle.EndTurnHotkey();case GameHotkey.Craft:return battle.CraftHotkey();case GameHotkey.CatalystOne:return battle.ToggleCatalystSlot(0);case GameHotkey.CatalystTwo:return battle.ToggleCatalystSlot(1);default:return false;}
    }
}
