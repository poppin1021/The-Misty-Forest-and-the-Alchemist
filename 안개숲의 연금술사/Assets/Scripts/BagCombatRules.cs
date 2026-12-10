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
        return RelicCatalog.PrepareEnemyAction(EnemyPatterns.Build(CurrentEnemyId(),combat,enemyAttackDamage,DifficultyRules.CombatMode(GameSession.CurrentSave)),GameSession.CurrentSave?.forestRun);
    }
    private void RestoreCombatRules(GameSaveData data)
    {
        CatalystCatalog.Normalize(GameSession.CurrentSave?.forestRun);
        combat=data.combatState!=null&&data.combatState.initialized?data.combatState.Copy():CombatState.New(data.turnNumber);
        if(data.combatState==null||!data.combatState.initialized)
        {
            if(CurrentEnemyId()=="wolf")combat.strength=(combat.actionsCompleted/3)*EnemyPatterns.WolfGrowth;
            if(CurrentEnemyId()=="roe"&&combat.step%3==2)combat.nextAttackBonus=EnemyPatterns.RoeBonus;
            if(CurrentEnemyId()=="stag"&&combat.step%4==2)combat.nextAttackBonus=EnemyPatterns.BossBonus;
            if(enemyPoisonStacks>0)combat.poisonTurns=EnemyPatterns.PoisonDuration;
        }
        if(combat.statusDurationVersion==0){combat.playerWeakTurns=Mathf.Max(0,combat.playerWeakPotions);combat.playerWeakPotions=0;combat.statusDurationVersion=1;}
        // 이전 버전의 첫 턴 저장은 이미 무작위 추가 추출을 받았으므로 다시 선택하지 않는다.
        if(combat.relicChoiceVersion==0){combat.compassChoiceUsed=turnNumber>1||hasDrawn;combat.relicChoiceVersion=1;}
        enemyPoisonStacks=combat.poisonTurns>0?PotionEffects.PoisonDamagePerTurn:0;
        if(RelicCatalog.Has(GameSession.CurrentSave?.forestRun,"purifying_bell")){combat.lockedHandIndex=-1;combat.corruptNextHand=false;}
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
        ApplyBurnAtPlayerTurnEnd();EnsureBearTransition();if(CheckBattleEnd())yield break;
        float started=Time.time;isTurnAnnouncing=true;
        if(battleHud!=null)battleHud.ClearProgress();
        if(turnBanner!=null)yield return turnBanner.Play(turnNumber,true);
        isTurnAnnouncing=false;if(CheckBattleEnd())yield break;
        float delay=Mathf.Max(0,enemyAttackDelay-(Time.time-started)*BattlePacing.Speed);if(delay>0)yield return BattlePacing.Wait(delay);
        combat.enemyArmor=0;
        EnsureBearTransition();if(CheckBattleEnd())yield break;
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
                int damage=EnemyPatterns.HitDamage(raw,enemyWeakTurns);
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
        ApplyEnemyTurnEndStatuses();EnsureBearTransition();
        if(CheckBattleEnd())yield break;
        yield return BattlePacing.Wait(enemyTurnEndDelay);
        enemyWeakTurns=Mathf.Max(0,enemyWeakTurns-1);enemyVulnerableTurns=Mathf.Max(0,enemyVulnerableTurns-1);
        isEnemyTurn=false;turnNumber++;StartTurn();
    }
    private void FinishEnemyAction(EnemyActionPlan action,int healthLost,int total)
    {
        if(action.hits.Length>0)combat.nextAttackBonus=0;
        combat.enemyArmor+=action.shield;combat.strength+=action.strengthGain;
        if(action.nextBonus>0)combat.nextAttackBonus=action.nextBonus;
        if(action.weakTurns>0)combat.playerWeakTurns=PotionEffects.AddStatusDuration(combat.playerWeakTurns,action.weakTurns);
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
    private void ApplyPoisonPotionEffects(PotionData potion)
    {
        int duration=PotionEffects.GetPoisonDuration(potion);
        if(duration<=0)return;
        if(potion.detonatesPoison && combat.poisonTurns>0)
        {
            int damage=RelicCatalog.PoisonExplosionDamage(combat.poisonTurns,GameSession.CurrentSave?.forestRun);
            combat.poisonTurns=0;enemyPoisonStacks=0;
            enemyHP=Mathf.Max(0,enemyHP-damage);
            ShowCombatFeedback(enemyTarget,"-"+damage+" 중독 폭발",CombatFeedbackKind.Poison);
            if(enemyHitReaction!=null)enemyHitReaction.PlayHit();
            EnsureBearTransition();
        }
        else
        {
            combat.poisonTurns=PotionEffects.AddPoisonDuration(combat.poisonTurns,duration);
            enemyPoisonStacks=RelicCatalog.PoisonDamage(GameSession.CurrentSave?.forestRun);
            ShowCombatFeedback(enemyTarget,"중독 "+combat.poisonTurns+"턴",CombatFeedbackKind.Poison);
        }
    }
    private void ApplyPlayerPotionHit(PotionData source)
    {
        int damage=EnemyPatterns.HitDamage(source.damage,combat.playerWeakTurns);
        int piercing=EnemyPatterns.HitDamage(source.piercingDamage,combat.playerWeakTurns);
        PotionDamage hit=PotionEffects.CalculateDirectDamage(damage,enemyVulnerableTurns,enemyBurnStacks,piercing);
        int blocked=Mathf.Min(combat.enemyArmor,hit.direct+hit.burn);combat.enemyArmor-=blocked;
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
        combat.lockedHandIndex=-1;
        if(RelicCatalog.Has(GameSession.CurrentSave?.forestRun,"purifying_bell")){combat.corruptNextHand=false;return;}
        if(!combat.corruptNextHand)return;combat.corruptNextHand=false;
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
        var text=new StringBuilder(a.name+(p.hits.Length>0?" "+p.DamageText():""));
        if(combat.playerBleed>=playerHP){text.Append("\n턴 종료의 출혈 피해로 쓰러질 예정입니다.");return text.ToString();}
        if(p.hits.Length>0){text.Append("\n이 적은 "+p.hits[0]+"의 피해로 "+(p.hits.Length>1?p.hits.Length+"번 ":"")+"공격하려고 합니다.");}
        if(a.shield>0)text.Append("\n방어도를 "+a.shield+" 얻으려고 합니다.");
        if(a.strengthGain>0)text.Append("\n힘을 "+a.strengthGain+" 얻으려고 합니다.");
        if(a.nextBonus>0)text.Append("\n다음 공격 강화 "+a.nextBonus+"을 얻으려고 합니다.");
        if(a.weakTurns>0)text.Append("\n플레이어에게 약화 "+a.weakTurns+"을 부여하려고 합니다.");
        if(a.bleed>0)text.Append("\n체력에 피해를 주면 출혈 "+a.bleed+"을 부여합니다.");
        if(a.corrupt)text.Append("\n오염 1을 부여해 손패 재료 1개를 돌진이 끝날 때까지 사용할 수 없게 합니다.");
        if(a.charge)text.Append("\n이 공격을 온전히 방어하면 다음 턴에 그로기 상태가 됩니다.");
        if(a.stagger)text.Append("\n이번 턴에는 행동하지 못하고 취약이 걸려 있습니다.");
        return text.ToString();
    }
    public int CombatValue(bool player,CombatMark key)
    {
        if(player)
        {
            switch(key){case CombatMark.Weak:return combat.playerWeakTurns;case CombatMark.Bleed:return combat.playerBleed;case CombatMark.Corruption:return combat.lockedHandIndex>=0?1:0;case CombatMark.Afterheat:return hasAfterheat?1:0;default:return 0;}
        }
        switch(key){case CombatMark.Armor:return combat.enemyArmor;case CombatMark.Strength:return combat.strength;case CombatMark.NextAttack:return combat.nextAttackBonus;case CombatMark.Weak:return enemyWeakTurns;case CombatMark.Poison:return Math.Max(0,combat.poisonTurns);case CombatMark.Burn:return enemyBurnStacks;case CombatMark.Vulnerable:return enemyVulnerableTurns;case CombatMark.PhaseTwo:return 0;default:return 0;}
    }
    public string CombatDescription(bool player,CombatMark key)
    {
        int value=CombatValue(player,key);string id;
        switch(key){
            case CombatMark.Armor:id="STA-E01";break;
            case CombatMark.Strength:id="STA-E02";break;
            case CombatMark.NextAttack:id="STA-E03";break;
            case CombatMark.Weak:id=player?"STA-P01":"STA-E04";break;
            case CombatMark.Poison:return "중독 "+value+"\n적 턴이 끝날 때마다 피해를 "+RelicCatalog.PoisonDamage(GameSession.CurrentSave?.forestRun)+" 받습니다. "+value+"턴 동안 유지됩니다.";
            case CombatMark.Burn:return "화상 "+value+"\n내 턴 종료 시 화상 피해를 "+value+" 받고 수치가 1 감소합니다. 방어도로 막을 수 있습니다.";
            case CombatMark.Vulnerable:id="STA-E07";break;
            case CombatMark.Bleed:return "출혈 "+value+"\n내 턴 종료 시 방어도를 무시하는 피해를 "+value+" 받고 수치가 1 감소합니다.";
            case CombatMark.Corruption:return "오염 "+value+"\n표시된 손패 재료 "+value+"개를 돌진이 끝날 때까지 사용할 수 없습니다.";
            case CombatMark.Afterheat:id="STA-P04";break;
            default:return "";
        }
        return ReviewedGameText.Get(id).Replace("<수치>",value.ToString());
    }
    private void ApplyEnemyTurnEndStatuses()
    {
        ApplyPoisonAtEnemyTurnEnd();
    }
    private void ApplyBurnAtPlayerTurnEnd()
    {
        if(enemyBurnStacks<=0||enemyHP<=0)return;
        int blocked=Mathf.Min(combat.enemyArmor,enemyBurnStacks);combat.enemyArmor-=blocked;
        int damage=enemyBurnStacks-blocked;enemyHP=Mathf.Max(0,enemyHP-damage);enemyBurnStacks=Mathf.Max(0,enemyBurnStacks-1);
        if(blocked>0)ShowCombatFeedback(enemyTarget,blocked+" 방어",CombatFeedbackKind.Armor);
        if(damage>0){ShowCombatFeedback(enemyTarget,"-"+damage+" 화상",CombatFeedbackKind.Burn);if(enemyHitReaction!=null)enemyHitReaction.PlayHit();}
        UpdateEnemyHPUI();UpdateEnemyStatusUI();
    }
    private void RefreshCombatIcons(){if(combatStatusUI!=null)combatStatusUI.Refresh(this,combat.poisonTurns);}
}
