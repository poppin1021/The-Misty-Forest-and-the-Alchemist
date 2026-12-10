using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TutorialState
{
    public bool enabled;
    public bool battle;
    public bool completed;
    public bool skipped;
    public int shopStep;
    public int battleStep;
    public bool inspectedBerry;
    public bool battleTipDismissed;
    public int entryHP;
    public TutorialState Copy() => (TutorialState)MemberwiseClone();
}

// 신규 슬롯에서만 명시적으로 켠다. 구형 저장과 일반 전투에는 적용하지 않는다.
public static class TutorialFlow
{
    public const int ShopFreeStep = 7;
    public const int BattleFreeStep = 7;
    public const int EnemyHP = 12;
    public const int EnemyDamage = 4;
    public static bool Active(GameSaveData d) => d?.tutorial != null && d.tutorial.enabled
        && !d.tutorial.completed && !d.tutorial.skipped;
    public static bool IsShop(GameSaveData d) => Active(d) && !d.tutorial.battle && d.sceneName == "Preparation";
    public static bool IsBattle(GameSaveData d) => Active(d) && d.tutorial.battle && d.sceneName == ForestJourney.BattleScene;
    public static void Begin(GameSaveData d) { bool played=TutorialHistory.HasPlayed; d.tutorial = new TutorialState { enabled = !played, completed = played, skipped = played }; }
    public static bool HasRequiredIngredients(IList<int> counts) => counts != null && counts.Count >= 2 && counts[0] > 0 && counts[1] > 0;
    public static bool CanDepart(GameSaveData d, IList<int> counts) => !IsShop(d)
        || d.tutorial.shopStep >= ShopFreeStep && HasRequiredIngredients(counts);
    public static bool CanAddShopIngredient(GameSaveData d,int index) => !IsShop(d)
        || d.tutorial.shopStep>=ShopFreeStep || d.tutorial.shopStep==2&&index==0 || d.tutorial.shopStep==3&&index==1;
    public static bool StartBattle(GameSaveData d)
    {
        if (!IsShop(d) || d.bagTokens == null || Array.IndexOf(d.bagTokens,"홍등열매") < 0 || Array.IndexOf(d.bagTokens,"갑각잎") < 0) return false;
        d.tutorial.battle = true; d.tutorial.battleStep = 0; d.tutorial.entryHP = d.playerHP;
        d.sceneName = ForestJourney.BattleScene; d.forestRun = null; d.hasBattleState = false;
        d.enemyHP = d.enemyMaxHP = EnemyHP; d.enemyAttackDamage = EnemyDamage;
        return true;
    }
    public static bool CompleteBattle(GameSaveData d, int hp)
    {
        if (!IsBattle(d) || hp <= 0) return false;
        d.playerHP = Math.Min(d.playerMaxHP,hp); d.tutorial.completed = true;
        d.tutorial.battle = false;
        ForestJourney.Start(d,Guid.NewGuid().GetHashCode());
        return true;
    }
    public static void SkipShop(GameSaveData d)
    {
        if (!IsShop(d)) return;
        d.tutorial.skipped = true;
    }
    public static bool SkipBattle(GameSaveData d)
    {
        if (!IsBattle(d)) return false;
        d.playerHP = Math.Max(1,d.tutorial.entryHP); d.tutorial.skipped = true; d.tutorial.battle = false;
        ForestJourney.Start(d,Guid.NewGuid().GetHashCode()); return true;
    }
    public static string ShopRequirement(GameSaveData d,IList<int> counts)
    {
        if (!IsShop(d)) return "";
        if (d.tutorial.shopStep < ShopFreeStep) return "안내창을 따라 구매 방법을 확인해주세요. 안내를 건너뛸 수도 있습니다.";
        return HasRequiredIngredients(counts) ? "" : "첫 조합에 사용할 홍등열매와 갑각잎을 한 개 이상씩 남겨주세요.";
    }
}
