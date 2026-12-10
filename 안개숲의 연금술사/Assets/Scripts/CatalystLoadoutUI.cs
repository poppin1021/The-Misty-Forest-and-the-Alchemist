using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CatalystLoadoutUI:MonoBehaviour
{
    [Serializable]public class Card{public string id;public Button button;public Image icon;public TMP_Text nameText,description,state;public UIHoverHint hint;}
    public GameObject panel;public Button openButton,closeButton;public TMP_Text count;public Card[] cards;public CatalystVisuals visuals;
    public bool IsOpen=>panel.activeSelf;
    void Awake(){openButton.onClick.AddListener(Open);closeButton.onClick.AddListener(Close);foreach(var c in cards){string id=c.id;c.button.onClick.AddListener(()=>Toggle(id));}panel.SetActive(false);}
    void LateUpdate(){var d=GameSession.CurrentSave;bool visible=ForestJourney.HasRun(d)&&d.forestRun.phase!=ForestPhase.Reward&&d.forestRun.phase!=ForestPhase.Cleared;openButton.gameObject.SetActive(visible);if(!visible&&IsOpen)Close();}
    public void Open(){if(SceneTransition.IsTransitioning||ForestJourney.IsActiveBattle(GameSession.CurrentSave)||!ForestJourney.HasRun(GameSession.CurrentSave))return;Refresh();panel.SetActive(true);panel.transform.SetAsLastSibling();}
    public void Close(){panel.SetActive(false);}
    public void Toggle(string id){var next=ForestJourney.Copy(GameSession.CurrentSave);if(!CatalystCatalog.ToggleEquip(next,id))return;if(ForestJourney.Commit(next,out _))Refresh();}
    public void Refresh()
    {
        var r=GameSession.CurrentSave?.forestRun;CatalystCatalog.Normalize(r);count.text="장착 "+(r?.equippedCatalysts?.Length??0)+" / 2";
        foreach(var c in cards){var d=CatalystCatalog.Find(c.id);bool owned=CatalystCatalog.Has(r,c.id),equipped=CatalystCatalog.Equipped(r,c.id);
            c.icon.sprite=visuals.Get(c.id);c.nameText.text=d.name;c.description.text=d.description;
            c.state.text=equipped?"장착 중 · 해제":owned?"장착":"미보유";c.icon.color=owned?Color.white:new Color(1,1,1,.3f);
            c.button.interactable=owned&&(equipped||r.equippedCatalysts.Length<2);
            c.hint.title=d.name;c.hint.category="촉매제 · 대기 "+d.cooldown+"턴";c.hint.description=d.description;
        }
    }
}
