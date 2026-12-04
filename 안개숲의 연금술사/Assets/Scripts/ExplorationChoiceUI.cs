using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 이벤트 결과를 추측하지 않고 공개된 비용·보상·확률만 표시한다.
public class ExplorationChoiceUI : MonoBehaviour
{
    public TMP_Text title,detail,costValue,rewardValue,secondValue;
    public Image costIcon,rewardIcon,secondIcon;
    public Sprite heart,coin,pouch,unknown,tea;
    public Sprite[] ingredients;
    Sprite Ingredient(string id){int i=Array.IndexOf(IngredientCatalog.AllIngredients,IngredientCatalog.Normalize(id));return i>=0&&i<ingredients.Length?ingredients[i]:pouch;}
    void Cost(Sprite s,string value){costIcon.sprite=s;costIcon.transform.parent.gameObject.SetActive(s!=null);costValue.text=value;}
    void Reward(Sprite s,string value){rewardIcon.sprite=s;rewardIcon.transform.parent.gameObject.SetActive(s!=null);rewardValue.text=value;}
    public void Show(GameSaveData data,int index,string label)
    {
        var lines=label.Split('\n');title.text=lines[0];detail.text=string.Join("\n",lines.Skip(1));Cost(null,"");Reward(null,"");secondIcon.transform.parent.gameObject.SetActive(false);secondValue.text="";
        var r=data.forestRun;var e=r.eventState;
        if(r.activePath?.kind==ForestNodeKind.Rest)
        {
            if(index==0){Reward(heart,"+"+ForestJourney.RestAmount(data));detail.text="체력 회복";}
            else if(index==1){Reward(Ingredient("홍등열매"),"+1");secondIcon.sprite=Ingredient("갑각잎");secondIcon.transform.parent.gameObject.SetActive(true);secondValue.text="+1";detail.text="재료 보충";}
            else{Cost(pouch,"-1");Reward(tea,"");detail.text="재료를 골라 차 끓이기";}
            return;
        }
        switch(e?.id)
        {
            case "grove":Reward(Ingredient(e.baseReward),index==0?"+1":"+2~3");if(index==1){Cost(heart,"-5");detail.text="35% 확률로 체력 소모";}else detail.text="안전하게 채집";break;
            case "bag":if(index==0){Reward(coin,"+16");detail.text="안전하게 획득";}else Reward(unknown,"");break;
            case "spring":Reward(heart,index==0?"+12":"+10");if(index==0){Cost(heart,"-6");detail.text="70% 회복 / 30% 피해";}else{Cost(Ingredient("갑각잎"),"-1");detail.text="재료로 걸러 안전하게 회복";}break;
            case "hollow":Reward(index==0?Ingredient(e.baseReward):unknown,index==0?"+1":"");if(index==0)detail.text="안전하게 채집";break;
            case "wanderer":Cost(coin,index==0?"-12":"-8");Reward(index==0?Ingredient(e.baseReward):unknown,index==0?"+1":"");detail.text=index==0?"공개된 재료 구매":"50% 재료 2개 / 50% 첨가제";break;
            case "tea":Reward(tea,"");detail.text="보유 재료를 골라 차 끓이기";break;
            case "altar":if(index==0){Cost(Ingredient((data.bagTokens??new string[0]).FirstOrDefault(IngredientCatalog.IsBase)),"-1");Reward(Ingredient(e.additiveReward),"+1");detail.text="기본 재료를 첨가제로 교환";}else{Cost(coin,"-10");Reward(heart,"+12");detail.text="코인을 바쳐 체력 회복";}break;
        }
    }
}
