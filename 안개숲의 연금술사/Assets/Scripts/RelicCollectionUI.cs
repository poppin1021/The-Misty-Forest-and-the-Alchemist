using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RelicCollectionUI : MonoBehaviour
{
    [Serializable]public class Slot{public GameObject root;public Image icon;public TMP_Text nameText,description;}
    public RelicVisualLibrary library;
    public Button openButton,closeButton;
    public TMP_Text stripLabel;
    public bool iconsOnly = true;
    public TMP_Text bonusText;
    public Image[] stripIcons;
    public GameObject panel;
    public Slot[] slots;
    public BagController battle;
    public static RelicCollectionUI Current {get;private set;}
    public static bool AnyOpen=>Current!=null&&Current.panel!=null&&Current.panel.activeSelf;
    string lastKey;
    bool pausedBattle;
    void Awake(){Current=this;openButton.onClick.AddListener(Open);closeButton.onClick.AddListener(Close);panel.SetActive(false);}
    void Update(){if(battle==null&&AnyOpen&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();}
    void LateUpdate()
    {
        var ids=GameSession.CurrentSave?.forestRun?.relics??new string[0];string key=string.Join(",",ids);
        if(key!=lastKey)
        {
            lastKey=key;
            if(stripLabel!=null){stripLabel.gameObject.SetActive(!iconsOnly);stripLabel.text=ids.Length==0?"유물 없음":"유물 "+ids.Length;}
            for(int i=0;i<stripIcons.Length;i++)
            {
                bool visible=i<ids.Length;
                var hover=stripIcons[i].GetComponent<RelicIconTooltip>();
                if(hover!=null)hover.relicId=visible?ids[i]:null;
                if(visible)stripIcons[i].sprite=library.Get(ids[i]);
                stripIcons[i].gameObject.SetActive(visible);
            }
        }
        openButton.interactable=battle==null||AnyOpen||battle.CanOpenBattleMenu();
    }
    public void Open()
    {
        if(SceneTransition.IsTransitioning||battle!=null&&!battle.CanOpenBattleMenu())return;
        if(battle!=null){if(!battle.PauseBattle())return;pausedBattle=true;}
        LateUpdate();
        var owned=GameSession.CurrentSave?.forestRun?.relics??new string[0];
        for(int i=0;i<slots.Length;i++)
        {
            bool visible=i<owned.Length;slots[i].root.SetActive(visible);if(!visible)continue;
            var relic=RelicCatalog.Find(owned[i]);slots[i].icon.sprite=library.Get(owned[i]);slots[i].nameText.text=relic?.name??owned[i];
            slots[i].description.text=(relic?.description??"");
        }
        var growth=GameSession.CurrentSave?.forestRun?.growth;
        if(bonusText!=null)bonusText.text="강화 효과: 공격 물약 +"+(growth?.attack??0)+" / 방어 물약 +"+(growth?.block??0)+" / 시작 방어도 +"+(growth?.startingArmor??0)+" / 첫 턴 추출 +"+(growth?.firstTurnDraw??0);
        panel.transform.SetAsLastSibling();panel.SetActive(true);
    }
    public void Close(){panel.SetActive(false);if(pausedBattle){pausedBattle=false;if(battle!=null)battle.ResumeBattle();}}
    void OnDestroy(){if(Current==this)Current=null;}
}
