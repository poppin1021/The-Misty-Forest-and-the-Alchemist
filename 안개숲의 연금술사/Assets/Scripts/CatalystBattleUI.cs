using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CatalystBattleUI:MonoBehaviour
{
    [Serializable]public class Slot{public Button button;public Image icon;public TMP_Text nameText,stateText;public UIHoverHint hint;}
    public BagController battle;public CatalystVisuals visuals;public Slot[] slots;
    void Awake(){for(int i=0;i<slots.Length;i++){int ix=i;slots[i].button.onClick.AddListener(()=>{var ids=GameSession.CurrentSave?.forestRun?.equippedCatalysts;if(ids!=null&&ix<ids.Length)battle.ToggleCatalyst(ids[ix]);});}}
    void LateUpdate()
    {
        var r=GameSession.CurrentSave?.forestRun;
        for(int i=0;i<slots.Length;i++){
            var s=slots[i];string id=r?.equippedCatalysts!=null&&i<r.equippedCatalysts.Length?r.equippedCatalysts[i]:null;
            var d=CatalystCatalog.Find(id);bool selected=d!=null&&battle.SelectedCatalyst==id;
            s.nameText.text=d==null?"촉매제":d.name.Replace(" 촉매제","");s.icon.sprite=d==null?null:visuals.Get(id);s.icon.enabled=s.icon.sprite!=null;
            s.button.interactable=d!=null&&(selected?battle.CanDragTokens():battle.CanSelectCatalyst(id));
            s.stateText.text=d==null?"없음":selected?"선택":battle.CatalystReady(id)?"준비":battle.CatalystReadyTurn(id)+"턴";
            s.stateText.color=selected?new Color32(255,209,102,255):Color.white;
            s.hint.title=d?.name??"촉매제";s.hint.category=d==null?"미장착":battle.CatalystReady(id)?"대기 "+d.cooldown+"턴":"다음 사용: "+battle.CatalystReadyTurn(id)+"턴";s.hint.description=d?.description??"탐험 중에 획득합니다.";
        }
    }
}
