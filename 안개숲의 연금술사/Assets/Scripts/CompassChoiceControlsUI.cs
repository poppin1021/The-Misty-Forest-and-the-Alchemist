using UnityEngine;
using UnityEngine.UI;

public class CompassChoiceControlsUI:MonoBehaviour
{
    public BagController battle;
    public Button openButton,closeButton,endTurnButton;
    void Awake(){openButton.onClick.AddListener(()=>battle.ReopenCompassChoice());closeButton.onClick.AddListener(()=>battle.DismissCompassChoice());}
    void LateUpdate()
    {
        openButton.gameObject.SetActive(battle.CompassPending&&!battle.CompassModalOpen);
        openButton.interactable=battle.CanOpenBattleMenu();
        closeButton.gameObject.SetActive(battle.CompassModalOpen);
        endTurnButton.interactable=battle.CanEndTurnNow;
    }
}
