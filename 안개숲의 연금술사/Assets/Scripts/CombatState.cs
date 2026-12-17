using System;
using UnityEngine;

[Serializable]
public class CombatState
{
    public bool initialized;
    public int step;
    public int actionsCompleted;
    public int strength;
    public int nextAttackBonus;
    public int enemyArmor;
    public bool bearPhaseTwo;
    public bool ragePending;
    public bool bossGuarded;
    public bool corruptNextHand;
    public int lockedHandIndex = -1;
    public int playerBleed; // 출혈의 남은 턴 수. 구형 저장 필드 이름은 유지한다.
    [HideInInspector] public int playerWeakPotions; // 구형 저장의 횟수 값
    public int playerWeakTurns;
    public int statusDurationVersion;
    public int poisonTurns;
    public int craftedPotions;
    public int relicChoiceVersion;
    public bool compassChoiceUsed;
    public int lastRefundTurn;
    public int lastCatalystTurn;
    public string selectedCatalyst;
    public int[] catalystReadyTurns = new int[4];
    public CombatState Copy() => JsonUtility.FromJson<CombatState>(JsonUtility.ToJson(this));
    public static CombatState New(int turn=1) => new CombatState { initialized=true,relicChoiceVersion=1,statusDurationVersion=1,step=Math.Max(0,turn-1),actionsCompleted=Math.Max(0,turn-1),lockedHandIndex=-1 };
}
