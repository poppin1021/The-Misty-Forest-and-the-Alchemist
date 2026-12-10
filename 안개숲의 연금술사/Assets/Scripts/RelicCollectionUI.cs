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
    [Header("Canvas에서 편집하는 유물 목록 페이지")]
    public Button previousPageButton,nextPageButton;
    public TMP_Text pageText,overflowText;
    public static RelicCollectionUI Current {get;private set;}
    public static bool AnyOpen=>Current!=null&&Current.panel!=null&&Current.panel.activeSelf;
    string lastKey;
    bool pausedBattle;
    int page;
    void Awake()
    {
        Current=this;openButton.onClick.AddListener(Open);closeButton.onClick.AddListener(Close);panel.SetActive(false);
        if(previousPageButton!=null)previousPageButton.onClick.AddListener(()=>ChangePage(-1));
        if(nextPageButton!=null)nextPageButton.onClick.AddListener(()=>ChangePage(1));
    }
    public bool externalEscapeHandling;
    void Update(){if(!externalEscapeHandling&&battle==null&&AnyOpen&&!ControlBindingsUI.BlocksGameplayInput&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();}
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
            if(overflowText!=null){int count=Math.Max(0,ids.Length-stripIcons.Length);overflowText.text=count>0?"+"+count:"";overflowText.gameObject.SetActive(count>0);}
            if(panel.activeSelf)RefreshPage();
        }
        openButton.interactable=battle==null||AnyOpen||battle.CanOpenBattleMenu();
    }
    public void Open()
    {
        if(SceneTransition.IsTransitioning||battle!=null&&!battle.CanOpenBattleMenu())return;
        if(battle!=null){if(!battle.PauseBattle())return;pausedBattle=true;}
        LateUpdate();page=0;RefreshPage();
        var growth=GameSession.CurrentSave?.forestRun?.growth;
        if(bonusText!=null)bonusText.text=RunGrowthText.Describe(growth);
        transform.SetAsLastSibling();panel.transform.SetAsLastSibling();panel.SetActive(true);
    }
    public void ChangePage(int delta){page+=delta;RefreshPage();}
    void RefreshPage()
    {
        var owned=GameSession.CurrentSave?.forestRun?.relics??new string[0];
        int count=Math.Max(1,slots.Length),pages=Math.Max(1,(owned.Length+count-1)/count);page=Mathf.Clamp(page,0,pages-1);
        for(int i=0;i<slots.Length;i++)
        {
            int index=page*count+i;bool visible=index<owned.Length;slots[i].root.SetActive(visible);if(!visible)continue;
            var relic=RelicCatalog.Find(owned[index]);slots[i].icon.sprite=library.Get(owned[index]);slots[i].nameText.text=relic?.name??owned[index];slots[i].description.text=relic?.description??"";
        }
        if(previousPageButton!=null){previousPageButton.gameObject.SetActive(pages>1);previousPageButton.interactable=page>0;}
        if(nextPageButton!=null){nextPageButton.gameObject.SetActive(pages>1);nextPageButton.interactable=page+1<pages;}
        if(pageText!=null){pageText.gameObject.SetActive(pages>1);pageText.text=(page+1)+" / "+pages;}
    }
    public void Close(){panel.SetActive(false);if(pausedBattle){pausedBattle=false;if(battle!=null)battle.ResumeBattle();}}
    void OnDestroy(){if(Current==this)Current=null;}
}

