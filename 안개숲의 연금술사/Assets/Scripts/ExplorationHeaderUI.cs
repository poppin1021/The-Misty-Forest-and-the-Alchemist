using TMPro;
using UnityEngine;

// 아이콘과 숫자의 위치는 Exploration Canvas에 저장한다.
public class ExplorationHeaderUI : MonoBehaviour
{
    public TMP_Text health,coins,materials;
    public void Refresh(GameSaveData data)
    {
        health.text=data.playerHP+" / "+data.playerMaxHP;
        coins.text=data.coins.ToString();materials.text=(data.bagTokens?.Length??0).ToString();
    }
}
