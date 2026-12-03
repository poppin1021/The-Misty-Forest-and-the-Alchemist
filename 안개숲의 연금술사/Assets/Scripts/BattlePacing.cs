using UnityEngine;

// 전투 연출만 배속한다. 게임의 timeScale과 일시정지는 건드리지 않는다.
public static class BattlePacing
{
    public static float Normalize(float value)=>value>=1.75f?2f:value>=1.25f?1.5f:1f;
    public static float Speed=>Normalize(GameSettings.Current?.battleSpeed??1f);
    public static float DeltaTime=>Time.deltaTime*Speed;
    public static float UnscaledDeltaTime=>Time.unscaledDeltaTime*Speed;
    public static WaitForSeconds Wait(float seconds)=>new WaitForSeconds(Mathf.Max(0,seconds)/Speed);
    public static WaitForSecondsRealtime WaitRealtime(float seconds)=>new WaitForSecondsRealtime(Mathf.Max(0,seconds)/Speed);
}
