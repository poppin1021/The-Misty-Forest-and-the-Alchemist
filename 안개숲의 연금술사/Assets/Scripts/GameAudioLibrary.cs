using System;
using UnityEngine;

public enum GameSfx{UiClick,IngredientIn,IngredientOut,Craft,PotionThrow,PotionBreak,Hit,Block,Heal,Status,PlayerTurn,EnemyTurn,Victory,Defeat,MapOpen,MapMove,AttackWind,Coin}

[CreateAssetMenu(menuName="안개숲/효과음 목록")]
public class GameAudioLibrary : ScriptableObject
{
    [Serializable] public class Cue
    {
        public GameSfx sound;
        public AudioClip[] clips;
        [Range(0f,1f)] public float volume=.4f;
        [Range(0f,.15f)] public float pitchVariation=.025f;
        [Min(0f)] public float minimumInterval=.04f;
        public bool menuSound;
        [Min(0f), Tooltip("클립 앞의 무음을 건너뛰는 시간(초)")] public float startOffsetSeconds;
    }
    public Cue[] cues;
    public Cue Find(GameSfx sound)=>Array.Find(cues??new Cue[0],c=>c!=null&&c.sound==sound);
}
