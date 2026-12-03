using System;
using TMPro;
using UnityEngine;

public enum CombatMark { Armor,Strength,NextAttack,Weak,Poison,Burn,Vulnerable,Bleed,Corruption,PhaseTwo,Afterheat }
public class CombatStatusUI : MonoBehaviour
{
    [Serializable] public class Slot { public bool player;public CombatMark key;public GameObject root;public TMP_Text value; }
    [SerializeField] private Slot[] slots;
    public void Refresh(BagController battle,int poisonTurns)
    {
        foreach(var slot in slots)
        {
            int value=battle.CombatValue(slot.player,slot.key);slot.root.SetActive(value>0);
            slot.value.text=slot.key==CombatMark.Poison?value+"·"+poisonTurns:value.ToString();
        }
    }
}
