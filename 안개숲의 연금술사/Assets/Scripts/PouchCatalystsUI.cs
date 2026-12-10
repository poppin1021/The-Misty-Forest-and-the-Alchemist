using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Canvas에 저장한 두 칸은 현재 장착 상태를 표시한다.
public class PouchCatalystsUI : MonoBehaviour
{
    [Serializable] public class Slot { public Image icon; public TMP_Text nameText,description; public UIHoverHint hint; }
    public CatalystVisuals visuals;
    public Slot[] slots;
    void OnEnable(){Refresh();}
    void LateUpdate(){Refresh();}
    public void Refresh()
    {
        var ids=GameSession.CurrentSave?.forestRun?.equippedCatalysts;
        for(int i=0;i<slots.Length;i++)
        {
            string id=ids!=null&&i<ids.Length?ids[i]:null;
            var d=CatalystCatalog.Find(id);var slot=slots[i];
            slot.icon.sprite=d==null?null:visuals.Get(id);slot.icon.enabled=slot.icon.sprite!=null;
            slot.nameText.text=d?.name??"미장착";slot.description.text=d?.description??"";
            slot.hint.title=d?.name??"촉매제";slot.hint.category="장착 촉매제 "+(i+1);slot.hint.description=d?.description??"장착한 촉매제가 없습니다.";
        }
    }
}
