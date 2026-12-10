using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Canvas에 저장된 아홉 재료 항목을 사용한다. 선택할 때 현재 가방에서 한 개만 가져온다.
public class TokenChoiceUI : MonoBehaviour
{
    [Serializable] public class Slot
    {
        public string ingredient;
        public Button button;
        public Image icon;
        public TMP_Text nameText,amountText;
    }
    public Transform optionsRoot;
    public TMP_FontAsset font;
    public TMP_Text titleText,guideText;
    public Slot[] slots;
    private Action<string> onSelected;
    private readonly Dictionary<string,string> availableTokens=new Dictionary<string,string>();
    public bool IsOpen=>gameObject.activeInHierarchy&&onSelected!=null;

    public static TokenChoiceUI Create(Transform parent,TMP_FontAsset fontAsset)
    {
        var existing=parent.GetComponentInChildren<TokenChoiceUI>(true);
        if(existing!=null)return existing;
        var root=Panel("TokenChoicePanel",parent,new Color(0,0,0,.65f));
        var rect=(RectTransform)root.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var ui=root.AddComponent<TokenChoiceUI>();ui.font=fontAsset;ui.BuildWindow();root.SetActive(false);return ui;
    }
    private void BuildWindow()
    {
        var window=Panel("ChoiceWindow",transform,new Color(.17f,.16f,.15f,1));At(window.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(1050,600));
        titleText=Text("ChoiceTitle",window.transform,"추출할 재료 선택",32);At(titleText.transform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-24),new Vector2(950,50));
        guideText=Text("ChoiceGuide",window.transform,"가방에 남은 재료 중 1개를 골라주세요.",24);At(guideText.transform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-80),new Vector2(950,60));
        var grid=new GameObject("Choices",typeof(RectTransform),typeof(GridLayoutGroup));grid.layer=gameObject.layer;grid.transform.SetParent(window.transform,false);
        At(grid.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-48),new Vector2(960,400));
        var layout=grid.GetComponent<GridLayoutGroup>();layout.cellSize=new Vector2(300,120);layout.spacing=new Vector2(18,18);layout.constraint=GridLayoutGroup.Constraint.FixedColumnCount;layout.constraintCount=3;layout.childAlignment=TextAnchor.MiddleCenter;optionsRoot=grid.transform;
        slots=IngredientCatalog.AllIngredients.Select(ingredient=>{
            var option=Panel("Choose_"+IngredientCatalog.Normalize(ingredient),optionsRoot,new Color(.24f,.22f,.20f,1));var button=option.AddComponent<Button>();button.targetGraphic=option.GetComponent<Image>();
            var icon=Panel("Icon",option.transform,Color.white).GetComponent<Image>();At(icon.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-96,10),new Vector2(70,70));icon.raycastTarget=false;icon.preserveAspect=true;
            var name=Text("Name",option.transform,IngredientCatalog.DisplayName(ingredient),24);At(name.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(45,12),new Vector2(185,68));
            var amount=Text("Amount",option.transform,"",20);At(amount.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,6),new Vector2(280,30));
            return new Slot{ingredient=ingredient,button=button,icon=icon,nameText=name,amountText=amount};
        }).ToArray();
    }
    public bool Show(IList<string> available,Func<string,Sprite> getSprite,Action<string> selected,string title="추출할 재료 선택",string guide="가방에 남은 재료 중 1개를 골라주세요.")
    {
        if(available==null||available.Count==0||selected==null)return false;
        availableTokens.Clear();var counts=new Dictionary<string,int>();
        foreach(string token in available){string key=IngredientCatalog.Normalize(token);if(!counts.ContainsKey(key)){counts[key]=0;availableTokens[key]=token;}counts[key]++;}
        int visible=0;
        foreach(var slot in slots??new Slot[0]){
            string key=IngredientCatalog.Normalize(slot.ingredient);counts.TryGetValue(key,out int count);slot.button.gameObject.SetActive(count>0);slot.button.onClick.RemoveAllListeners();
            if(count<=0)continue;visible++;slot.button.onClick.AddListener(()=>Select(key));slot.button.interactable=true;
            slot.icon.sprite=getSprite(slot.ingredient);slot.icon.enabled=slot.icon.sprite!=null;slot.icon.preserveAspect=true;
            slot.nameText.text=IngredientCatalog.DisplayName(slot.ingredient);slot.amountText.text="남은 수량 "+count+"개";
        }
        if(visible==0)return false;
        titleText.text=title;guideText.text=guide;onSelected=selected;gameObject.SetActive(true);transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(optionsRoot as RectTransform);return true;
    }
    private void Select(string normalized)
    {
        if(!IsOpen||!availableTokens.TryGetValue(normalized,out string token))return;
        var selected=onSelected;Hide();selected(token);
    }
    public void Hide(){onSelected=null;availableTokens.Clear();gameObject.SetActive(false);}
    private static GameObject Panel(string name,Transform parent,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);go.GetComponent<Image>().color=color;return go;}
    private TMP_Text Text(string name,Transform parent,string value,float size){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var t=go.GetComponent<TMP_Text>();t.font=font;t.fontSize=size;t.color=Color.white;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.text=value;return t;}
    private static void At(Transform t,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size){var r=(RectTransform)t;r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=pos;r.sizeDelta=size;r.localScale=Vector3.one;}
}
