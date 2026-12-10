using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExplorationChoiceUI:MonoBehaviour
{
    public TMP_Text title,detail,costValue,rewardValue,secondValue;
    public Image costIcon,rewardIcon,secondIcon;
    public Sprite heart,coin,pouch,unknown,tea;
    public Sprite[] ingredients;
    public UIHoverHint choiceHint;
    public Color normalChoice=Color.white,yellowBundle=new Color(1,.87f,.56f,1),purpleBundle=new Color(.85f,.68f,1,1);
    Sprite Ingredient(string id){int i=Array.IndexOf(IngredientCatalog.AllIngredients,IngredientCatalog.Normalize(id));return i>=0&&i<ingredients.Length?ingredients[i]:pouch;}
    void Cost(Sprite s,string value){costIcon.sprite=s;costIcon.transform.parent.gameObject.SetActive(s!=null);costValue.text=value;}
    void Reward(Sprite s,string value){rewardIcon.sprite=s;rewardIcon.transform.parent.gameObject.SetActive(s!=null);rewardValue.text=value;}
    public void Show(GameSaveData data,int index,string label)
    {
        var lines=label.Split('\n');title.text=lines[0];detail.text=string.Join("\n",lines,1,lines.Length-1);Cost(null,"");Reward(null,"");secondIcon.transform.parent.gameObject.SetActive(false);secondValue.text="";
        rewardIcon.color=Color.white;var image=GetComponent<Image>();if(image!=null)image.color=normalChoice;
        if(choiceHint!=null){choiceHint.title=title.text;choiceHint.category="선택 결과";choiceHint.description=detail.text;}
        var r=data.forestRun;var e=r.eventState;
        if(r.activePath?.kind==ForestNodeKind.Rest){
            if(index==0){Reward(heart,"+"+ForestJourney.RestAmount(data));detail.text="최대 체력의 30% 회복";}
            else if(index==1){Reward(unknown,"+1");detail.text="무작위 재료 1개 획득";}
            else{Cost(pouch,"-1");Reward(tea,"");detail.text="재료를 골라 차 끓이기";}
            return;
        }
        switch(e?.id){
            case "grove":Reward(unknown,index==0?"+1":"+2");if(index==1){Cost(heart,"-5");detail.text="35% 확률로 체력 소모";}else detail.text="안전하게 채집";break;
            case "bag":Reward(coin,"+15");if(index==0)detail.text="코인 15개 획득";else{Cost(heart,"-5");secondIcon.sprite=unknown;secondIcon.transform.parent.gameObject.SetActive(true);secondValue.text="+1";detail.text="체력 5 소모 / 재료 1개 획득";}break;
            case "spring":Reward(heart,index==0?"+10":"+15");if(index==0){Cost(heart,"-6");detail.text="70% 회복 / 30% 피해";}else{Cost(Ingredient("갑각잎"),"-1");detail.text="갑각잎으로 걸러 마시기";}break;
            case "hollow":if(index==0){Reward(unknown,"");detail.text="40% 재료 / 40% 아무 일 없음\n20% 기습 전투";}else detail.text="아무 일도 일어나지 않습니다.";break;
            case "wanderer":Reward(pouch,"?");if(image!=null)image.color=index==0?yellowBundle:purpleBundle;rewardIcon.color=index==0?yellowBundle:purpleBundle;detail.text=index==0?"소량의 무작위 보상":"20% 확률로 체력 10 소모";if(choiceHint!=null)choiceHint.description=ForestEvents.BundleDescription(index==1)+(index==0?"\n최대 체력이면 회복 대신 코인 6개를 받습니다.":"\n미보유 유물이 없으면 유물 대신 코인 45개를 받습니다.");break;
            case "tea":Reward(tea,"");detail.text="보유 재료를 골라 차 끓이기";break;
            case "altar":if(index==0){Cost(pouch,"-1");Reward(unknown,"");detail.text="바칠 재료와 보상 선택";}else{Cost(heart,"-10");Reward(unknown,"+1");detail.text="50% 유물 획득\n50% 체력 소모";}break;
        }
        if(e?.id!="wanderer")rewardIcon.color=Color.white;
    }
}
