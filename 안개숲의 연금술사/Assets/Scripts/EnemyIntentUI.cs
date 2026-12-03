using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 여러 효과가 있는 한 행동도 하나의 합성 아이콘과 공격 수치로 표시한다.
public class EnemyIntentUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup visibility;
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private Image actionIcon;
    [SerializeField] private Image effectIcon;
    [SerializeField] private TMP_Text effectValue;
    [SerializeField] private GameObject secondaryRoot;
    [SerializeField] private Image accent;
    [SerializeField] private Sprite attackSprite,preparationSprite,shieldSprite,weakSprite,strengthSprite,bleedSprite,corruptionSprite;
    [Header("한 아이콘 안에 겹쳐 표시할 효과 표식")]
    [SerializeField] private Image combinedEffectMark;
    [Header("전용 합성 원화가 생기면 연결 (비워두면 아이콘 안에 표식을 겹칩니다)")]
    [SerializeField] private Sprite attackBleedSprite,attackWeakSprite,attackCorruptionSprite,attackStrengthSprite;
    [SerializeField] private Color attackColor=new Color32(244,155,130,255);
    [SerializeField] private Color preparationColor=new Color32(192,159,228,255);

    public void Hide()
    {
        visibility.alpha=0;visibility.blocksRaycasts=false;
        if(combinedEffectMark!=null)combinedEffectMark.gameObject.SetActive(false);
    }
    public void Show(EnemyActionPlan a,EnemyAttackPreview p,EnemyActionPlan next,EnemyAttackPreview nextPreview,int armor,bool poisonedOut,bool executing)
    {
        visibility.alpha=1;visibility.blocksRaycasts=true;
        if(secondaryRoot!=null)secondaryRoot.SetActive(false);
        if(combinedEffectMark!=null)combinedEffectMark.gameObject.SetActive(false);
        actionIcon.sprite=attackSprite;damageText.text=poisonedOut?"0":p.DamageText();
        if(a.hits.Length==0)
        {
            actionIcon.sprite=a.shield>0?shieldSprite:a.weakPotions>0?weakSprite:a.strengthGain>0||a.nextBonus>0?strengthSprite:preparationSprite;
            int value=a.shield>0?a.shield:a.weakPotions>0?a.weakPotions:a.strengthGain>0?a.strengthGain:a.nextBonus>0?a.nextBonus:1;
            damageText.text=(a.shield>0||a.strengthGain>0||a.nextBonus>0?"+":"")+value;
        }
        if(poisonedOut){actionIcon.sprite=preparationSprite;damageText.text="0";}
        else
        {
            Sprite mark=null,whole=null;
            bool attacking=a.hits.Length>0;
            if(a.corrupt){mark=corruptionSprite;whole=attacking?attackCorruptionSprite:null;}
            else if(attacking&&a.bleed>0){mark=bleedSprite;whole=attackBleedSprite;}
            else if(attacking&&a.weakPotions>0){mark=weakSprite;whole=attackWeakSprite;}
            else if(attacking&&(a.strengthGain>0||a.nextBonus>0)){mark=strengthSprite;whole=attackStrengthSprite;}
            else if(attacking&&a.shield>0)mark=shieldSprite;
            if(whole!=null)actionIcon.sprite=whole;
            else if(mark!=null&&combinedEffectMark!=null)
            {
                combinedEffectMark.sprite=mark;
                combinedEffectMark.gameObject.SetActive(true);
            }
        }
        if(accent!=null)accent.color=a.IsPreparation?preparationColor:attackColor;
        damageText.color=a.IsPreparation?preparationColor:attackColor;
    }
    public void ShowHit(int index,int count){damageText.text=index+" / "+count;}
}
