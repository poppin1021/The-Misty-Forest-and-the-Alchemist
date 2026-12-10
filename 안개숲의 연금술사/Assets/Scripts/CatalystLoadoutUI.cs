using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 새 촉매제 획득 시에만 여는 교체 창. 모든 요소는 Exploration Canvas에서 편집한다.
public class CatalystLoadoutUI:MonoBehaviour
{
    [Serializable]public class Card{public string id;public Button button;public Image icon;public TMP_Text nameText,description,state;public UIHoverHint hint;}
    public GameObject panel;public Button openButton,closeButton;public TMP_Text count;public Card[] cards;public CatalystVisuals visuals;
    private Func<string,bool> replace;
    public bool IsOpen=>panel.activeSelf;
    void Awake(){if(openButton!=null)openButton.gameObject.SetActive(false);closeButton.onClick.AddListener(Close);for(int i=0;i<cards.Length;i++){int ix=i;cards[i].button.onClick.AddListener(()=>Select(ix));}panel.SetActive(false);}
    void LateUpdate(){if(openButton!=null&&openButton.gameObject.activeSelf)openButton.gameObject.SetActive(false);}
    public void Open(){} // 구형 버튼에 저장된 연결도 관리 창을 열지 않는다.
    public void Toggle(string id){}
    public void OpenReplacement(string newId,Func<string,bool> onReplace)
    {
        var r=GameSession.CurrentSave?.forestRun;if(!CatalystCatalog.NeedsReplacement(r,newId))return;
        replace=onReplace;count.text=CatalystCatalog.Find(newId).name+" · 교체할 촉매제를 고르세요.";
        for(int i=0;i<cards.Length;i++){
            var c=cards[i];bool active=i<r.equippedCatalysts.Length;c.button.gameObject.SetActive(active);if(!active)continue;
            c.id=r.equippedCatalysts[i];var d=CatalystCatalog.Find(c.id);c.icon.sprite=visuals.Get(c.id);c.icon.color=Color.white;
            c.nameText.text=d.name;c.description.text=d.description;c.state.text="이 촉매제와 교체";c.button.interactable=true;
            c.hint.title=d.name;c.hint.category="장착 중";c.hint.description=d.description;
        }
        panel.SetActive(true);panel.transform.SetAsLastSibling();
    }
    void Select(int slot){if(slot<0||slot>=cards.Length||replace==null)return;if(replace(cards[slot].id))Close();}
    public void Close(){replace=null;panel.SetActive(false);}
    public void Refresh(){}
}
