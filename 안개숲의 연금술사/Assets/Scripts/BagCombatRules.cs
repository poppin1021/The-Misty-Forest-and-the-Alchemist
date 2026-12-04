using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public partial class BagController
{
    [SerializeField] private CombatStatusUI combatStatusUI;
    private CombatState combat = CombatState.New();
    private EnemyActionPlan PredictEnemyAction()
    {
        string id=CurrentEnemyId();
        if(id=="bear"&&!combat.bearPhaseTwo&&!combat.ragePending&&combat.poisonTurns>0&&enemyPoisonStacks>0)
        {
            int afterPoison=enemyHP-PotionEffects.CalculatePoisonDamage(enemyPoisonStacks);
            if(afterPoison>0&&afterPoison*2<=enemyMaxHP)
            {
                var predicted=combat.Copy();predicted.ragePending=true;
                var action=EnemyPatterns.Build(id,predicted,enemyAttackDamage);
                action.explanation="행동 전 독 피해로 체력이 절반 이하가 되어 분노할 예정입니다.\n"+action.explanation;
                return action;
            }
        }
        return EnemyPatterns.Build(id,combat,enemyAttackDamage);
    }
    private void RestoreCombatRules(GameSaveData data)
    {
        combat=data.combatState!=null&&data.combatState.initialized?data.combatState.Copy():CombatState.New(data.turnNumber);
        if(data.combatState==null||!data.combatState.initialized)
        {
            if(CurrentEnemyId()=="wolf")combat.strength=(combat.actionsCompleted/3)*EnemyPatterns.WolfGrowth;
            if(CurrentEnemyId()=="roe"&&combat.step%3==2)combat.nextAttackBonus=EnemyPatterns.RoeBonus;
            if(CurrentEnemyId()=="stag"&&combat.step%4==2)combat.nextAttackBonus=EnemyPatterns.BossBonus;
            if(enemyPoisonStacks>0)combat.poisonTurns=EnemyPatterns.PoisonDuration;
        }
        if(combat.lockedHandIndex<0||combat.lockedHandIndex>=handTokens.Count)combat.lockedHandIndex=-1;
        EnsureBearTransition();
    }
    private void EnsureBearTransition()
    {
        if(CurrentEnemyId()=="bear"&&enemyHP>0&&enemyHP*2<=enemyMaxHP&&!combat.bearPhaseTwo&&!combat.ragePending)
        {
            combat.ragePending=true;
            if(battleHud!=null)battleHud.ShowProgress("큰곰이 분노를 준비합니다!");
        }
    }
    private IEnumerator EnemyTurnRoutine()
    {
        if(combat.playerBleed>0)
        {
            int damage=combat.playerBleed--;playerHP=Mathf.Max(0,playerHP-damage);
            ShowCombatFeedback(playerTarget,"-"+damage+" 출혈",CombatFeedbackKind.Damage);
            if(combatFeedback!=null)combatFeedback.FlashPlayerDamage();
            UpdatePlayerStatusUI();if(CheckBattleEnd())yield break;
        }
        float started=Time.time;isTurnAnnouncing=true;
        if(battleHud!=null)battleHud.ClearProgress();
        if(turnBanner!=null)yield return turnBanner.Play(turnNumber,true);
        isTurnAnnouncing=false;if(CheckBattleEnd())yield break;
        float delay=Mathf.Max(0,enemyAttackDelay-(Time.time-started)*BattlePacing.Speed);if(delay>0)yield return BattlePacing.Wait(delay);
        combat.enemyArmor=0;
        ApplyPoisonBeforeEnemyAction();EnsureBearTransition();if(CheckBattleEnd())yield break;
        EnemyActionPlan action=GetEnemyActionPlan();int healthLost=0,total=0;
        if(action.hits.Length==0)
        {
            if(battleHud!=null)battleHud.ShowProgress(action.name);
            ShowCombatFeedback(enemyTarget,action.name,CombatFeedbackKind.Debuff);
            if(combatFeedback!=null&&!action.stagger)combatFeedback.Pulse(enemyTarget,CombatFeedbackKind.Debuff);
            yield return BattlePacing.Wait(.4f);
        }
        for(int i=0;i<action.hits.Length;i++)
        {
            if(CheckBattleEnd())yield break;
            int raw=action.hits[i],strike=i+1;
            if(battleHud!=null)battleHud.ShowProgress(action.name+(action.hits.Length>1?" · "+strike+" / "+action.hits.Length:""));
            Action impact=()=>
            {
                int damage=EnemyPatterns.HitDamage(raw,enemyWeakTurns);if(enemyWeakTurns>0)enemyWeakTurns--;
                int blocked=Mathf.Min(playerArmor,damage);playerArmor-=blocked;int hpDamage=damage-blocked;
                total+=damage;healthLost+=hpDamage;playerHP=Mathf.Max(0,playerHP-hpDamage);
                if(hpDamage>0&&action.bleed>0)combat.playerBleed+=action.bleed;
                if(blocked>0)ShowCombatFeedback(playerTarget,blocked+" 방어",CombatFeedbackKind.Armor);
                if(hpDamage>0)
                {
                    ShowCombatFeedback(playerTarget,"-"+hpDamage,CombatFeedbackKind.Damage);
                    if(playerHitReaction!=null)playerHitReaction.PlayHit();if(combatFeedback!=null)combatFeedback.FlashPlayerDamage();
                }
                UpdatePlayerStatusUI();UpdateEnemyStatusUI();
                if(enemyIntentUI!=null&&playerHP>0)enemyIntentUI.ShowHit(strike,action.hits.Length);
                CheckBattleEnd();
            };
            if(enemyAttackMotion!=null)yield return enemyAttackMotion.PlayAttack(impact);else impact();
            if(CheckBattleEnd())yield break;
            if(i+1<action.hits.Length&&multiHitInterval>0)yield return BattlePacing.Wait(multiHitInterval);
        }
        FinishEnemyAction(action,healthLost,total);
        if(CheckBattleEnd())yield break;
        yield return BattlePacing.Wait(enemyTurnEndDelay);
        enemyVulnerableTurns=Mathf.Max(0,enemyVulnerableTurns-1);enemyBurnStacks=Mathf.Max(0,enemyBurnStacks-1);
        isEnemyTurn=false;turnNumber++;StartTurn();
    }
    private void FinishEnemyAction(EnemyActionPlan action,int healthLost,int total)
    {
        if(action.hits.Length>0)combat.nextAttackBonus=0;
        combat.enemyArmor+=action.shield;combat.strength+=action.strengthGain;
        if(action.nextBonus>0)combat.nextAttackBonus=action.nextBonus;
        if(action.weakPotions>0)combat.playerWeakPotions=Mathf.Max(combat.playerWeakPotions,action.weakPotions);
        if(action.corrupt)combat.corruptNextHand=true;
        if(action.charge)
        {
            combat.lockedHandIndex=-1;combat.bossGuarded=healthLost==0&&total>0;
            if(combat.bossGuarded)
            {
                enemyVulnerableTurns=Mathf.Max(enemyVulnerableTurns,2);
                ShowCombatFeedback(enemyTarget,"완전 방어 · 그로기",CombatFeedbackKind.Debuff);
                if(battleHud!=null)battleHud.ShowProgress("돌진 완전 방어! 다음 턴이 공격 기회입니다.");
            }
        }
        combat.actionsCompleted++;
        if(action.rage){combat.ragePending=false;combat.bearPhaseTwo=true;combat.step=0;}
        else combat.step++;
        if(action.stagger)combat.bossGuarded=false;
        UpdateEnemyStatusUI();UpdatePlayerStatusUI();
    }
    private void ApplyPlayerPotionHit(PotionData source)
    {
        int damage=EnemyPatterns.HitDamage(source.damage,combat.playerWeakPotions);
        if(combat.playerWeakPotions>0)combat.playerWeakPotions--;
        PotionDamage hit=PotionEffects.CalculateDirectDamage(damage,enemyVulnerableTurns,enemyBurnStacks);
        int blocked=Mathf.Min(combat.enemyArmor,hit.Total);combat.enemyArmor-=blocked;
        int hpDamage=hit.Total-blocked;enemyHP=Mathf.Max(0,enemyHP-hpDamage);
        if(blocked>0)ShowCombatFeedback(enemyTarget,blocked+" 방어",CombatFeedbackKind.Armor);
        if(hpDamage>0)
        {
            ShowCombatFeedback(enemyTarget,"-"+hpDamage+(hit.burn>0?" (화상 포함)":""),CombatFeedbackKind.Damage);
            if(enemyHitReaction!=null)enemyHitReaction.PlayHit();if(combatFeedback!=null)combatFeedback.Pulse(enemyTarget,CombatFeedbackKind.Damage);
        }
        EnsureBearTransition();
    }
    public bool CanDragToken(int index,bool fromCauldron)
        =>CanDragTokens()&&index>=0&&index<(fromCauldron?cauldronTokens.Count:handTokens.Count)
            &&(fromCauldron||index!=combat.lockedHandIndex)
            &&TutorialAllowsMove((fromCauldron?cauldronTokens:handTokens)[index],fromCauldron);
    private void AssignCorruptionForHand()
    {
        combat.lockedHandIndex=-1;if(!combat.corruptNextHand)return;combat.corruptNextHand=false;
        var candidates=new List<int>();bool hadRecipe=HasHandRecipe(-1);
        for(int i=0;i<handTokens.Count;i++)if(!hadRecipe||HasHandRecipe(i))candidates.Add(i);
        if(candidates.Count>0)combat.lockedHandIndex=candidates[UnityEngine.Random.Range(0,candidates.Count)];
    }
    private bool HasHandRecipe(int skip)
    {
        var items=new List<string>();for(int i=0;i<handTokens.Count;i++)if(i!=skip)items.Add(handTokens[i]);
        for(int a=0;a<items.Count;a++)for(int b=a+1;b<items.Count;b++)
        {
            if(PotionRecipes.Create(new List<string>{items[a],items[b]})!=null)return true;
            for(int c=b+1;c<items.Count;c++)if(PotionRecipes.Create(new List<string>{items[a],items[b],items[c]})!=null)return true;
        }
        return false;
    }
    private void ConfigureHandToken(Button button,int index)
    {
        bool locked=index==combat.lockedHandIndex;button.interactable=CanDragToken(index,false);
        var mark=button.transform.Find("ContaminationMark");if(mark!=null)mark.gameObject.SetActive(locked);
        var icon=button.transform.Find("TokenIcon").GetComponent<Image>();icon.color=locked?new Color(.55f,.35f,.65f,.65f)
            :TutorialFlow.IsBattle(GameSession.CurrentSave)&&!TutorialAllowsMove(handTokens[index],false)?new Color(1,1,1,.35f):Color.white;
        button.GetComponent<IngredientTooltipTrigger>()?.SetCorrupted(locked);
    }
    private string AdvancedIntentTooltip()
    {
        var a=GetEnemyActionPlan();var p=EnemyAttackPreview.Calculate(a,enemyWeakTurns,playerArmor);
        var text=new StringBuilder(ForestEnemyCatalog.Name(CurrentEnemyId())+"\n"+a.name+"\n\n");
        if(combat.playerBleed>0)text.AppendLine("턴 종료 출혈 피해 "+combat.playerBleed+" (방어도 무시)");
        if(combat.playerBleed>=playerHP){text.Append("출혈로 쓰러질 예정입니다. 적은 공격하지 않습니다.");return text.ToString();}
        if(enemyPoisonStacks>0&&combat.poisonTurns>0)
        {
            text.AppendLine("적 행동 전 독 피해 "+enemyPoisonStacks);
            if(enemyPoisonStacks>=enemyHP){text.Append("독으로 적이 쓰러질 예정입니다. 예상 공격 피해 0");return text.ToString();}
        }
        if(a.hits.Length>0)
        {
            text.AppendLine("공격 "+p.DamageText()+" · 총 "+p.totalDamage+" 피해");
            if(enemyWeakTurns>0)text.AppendLine("약화는 각 타격에 1회씩 적용됩니다.");
            text.AppendLine("현재 방어도 "+playerArmor+" · 차단 "+p.blockedDamage);
            text.AppendLine("출혈 포함 예상 체력 피해 "+(p.healthDamage+combat.playerBleed));
        }
        if(a.shield>0)text.AppendLine("방어도 +"+a.shield+" · 다음 자기 행동 시작 시 소멸");
        if(a.strengthGain>0)text.AppendLine("행동 후 힘 +"+a.strengthGain+" · 전투 내내 유지, 타격마다 추가");
        if(a.nextBonus>0)text.AppendLine("다음 공격 1회 강화 +"+a.nextBonus);
        if(a.weakPotions>0)text.AppendLine("플레이어 약화 "+a.weakPotions+"회 · 공격 물약 효과의 직접 피해 25% 감소\n회복과 방어는 유지, 재부여 시 횟수 갱신");
        if(a.bleed>0)text.AppendLine("체력 피해를 받으면 출혈 +"+a.bleed+" · 턴 종료마다 피해 후 1 감소, 재부여 시 합산");
        if(a.corrupt)text.AppendLine("다음 손패 재료 1개 사용 불가 · 이번 돌진 후 해제\n최소 한 가지 물약 조합을 남기는 대상으로 선택합니다.");
        if(a.charge)text.AppendLine("전부 방어하면 다음 행동이 그로기로 바뀌며, 다음 플레이어 턴에 받는 직접 피해 50% 증가\n체력 피해를 받으면 다음 행동은 추격 공격");
        if(a.stagger)text.AppendLine("이번에는 행동하지 못합니다. 이후 뿔 공격부터 반복합니다.");
        if(!string.IsNullOrEmpty(a.explanation))text.Append(a.explanation);
        return text.ToString().TrimEnd();
    }
    public int CombatValue(bool player,CombatMark key)
    {
        if(player)
        {
            switch(key){case CombatMark.Weak:return combat.playerWeakPotions;case CombatMark.Bleed:return combat.playerBleed;case CombatMark.Corruption:return combat.lockedHandIndex>=0?1:0;case CombatMark.Afterheat:return hasAfterheat?1:0;default:return 0;}
        }
        switch(key){case CombatMark.Armor:return combat.enemyArmor;case CombatMark.Strength:return combat.strength;case CombatMark.NextAttack:return combat.nextAttackBonus;case CombatMark.Weak:return enemyWeakTurns;case CombatMark.Poison:return combat.poisonTurns>0?enemyPoisonStacks:0;case CombatMark.Burn:return enemyBurnStacks;case CombatMark.Vulnerable:return enemyVulnerableTurns;case CombatMark.PhaseTwo:return combat.bearPhaseTwo?2:combat.ragePending?1:0;default:return 0;}
    }
    public string CombatDescription(bool player,CombatMark key)
    {
        int value=CombatValue(player,key);
        switch(key)
        {
            case CombatMark.Armor:return "방어도 "+value+"\n직접 물약 피해를 먼저 막습니다. 독은 방어도를 무시합니다. 다음 자기 행동 시작 시 소멸합니다.";
            case CombatMark.Strength:return "힘 "+value+"\n모든 타격에 피해 +"+value+". 전투가 끝날 때까지 유지됩니다.";
            case CombatMark.NextAttack:return "다음 공격 강화 +"+value+"\n다음 공격 행동 1회에 적용한 후 소모됩니다.";
            case CombatMark.Weak:return player?"약화 "+value+"회\n공격 물약 효과가 발동할 때마다 직접 피해가 25% 감소하고 1회 소모됩니다. 재발동도 포함합니다. 회복·방어는 유지됩니다.":"약화 "+value+"회\n각 타격의 피해가 25% 감소하고 1회 소모됩니다. 준비 행동에는 소모되지 않습니다.";
            case CombatMark.Bleed:return "출혈 "+value+"\n내 턴 종료 시 "+value+" 피해를 받고 1 감소합니다. 방어도를 무시합니다. 출혈 재부여 시 수치를 합산하여 피해와 기간이 함께 증가합니다.";
            case CombatMark.Poison:return "독 "+value+" · "+combat.poisonTurns+"턴\n적 행동 전에 매번 "+value+" 피해. 피해량은 유지되고 기간만 줄어듭니다. 재부여 시 피해는 합산하지 않고 강한 수치를 유지하며 기간을 갱신합니다.";
            case CombatMark.Burn:return "화상 "+value+"\n직접 공격 물약이 적중할 때 추가 피해. 적 행동 종료마다 1 감소합니다.";
            case CombatMark.Vulnerable:return "취약 "+value+"턴\n받는 직접 피해 50% 증가. 적 행동 종료마다 1 감소합니다.";
            case CombatMark.Corruption:return "재료 오염 1개\n보라색 표식의 손패 재료 하나를 사용할 수 없습니다. 같은 종류의 다른 재료는 사용할 수 있습니다. 돌진이 끝나면 해제됩니다.";
            case CombatMark.Afterheat:return "잔열\n다음 물약 1개의 효과가 강화됩니다.";
            default:return combat.ragePending?"분노 전환\n기존 행동 대신 힘 +3을 얻고 2페이즈의 첫 행동부터 시작합니다.":"2페이즈\n광폭 할퀴기 → 강화 → 몸통 들이받기 → 출혈 물어뜯기";
        }
    }
    private void RefreshCombatIcons(){if(combatStatusUI!=null)combatStatusUI.Refresh(this,combat.poisonTurns);}
}
