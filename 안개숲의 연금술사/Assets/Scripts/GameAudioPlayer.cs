using System;
using System.Collections.Generic;
using UnityEngine;

// 각 씬의 Canvas에 저장한 AudioSource를 사용한다. 전역 음량은 기존 설정을 따른다.
public class GameAudioPlayer : MonoBehaviour
{
    [Header("검수 완료한 효과음만 사용")]
    [InspectorName("승인된 효과음만 재생")]
    public bool buttonSoundsOnly = true;
    public GameAudioLibrary library;
    public AudioSource menuSource;
    public AudioSource[] effectSources;
    public static GameAudioPlayer Current{get;private set;}
    public event Action<GameSfx> Played;
    private readonly Dictionary<GameSfx,double> lastPlayed=new Dictionary<GameSfx,double>();
    // 음향의 임의 변화가 전투/지도 생성용 Unity Random 상태를 바꾸지 않게 분리한다.
    private readonly System.Random variation=new System.Random();
    private int nextVoice;
    private bool effectsPaused;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic(){Current=null;}
    private void OnEnable(){Current=this;}
    private void OnDisable(){if(Current==this)Current=null;StopAll();}
    public static void Emit(GameSfx sound){if(Current!=null)Current.Play(sound);}
    public static void PauseEffects(bool paused){if(Current!=null)Current.SetEffectsPaused(paused);}
    public void Play(GameSfx sound)
    {
        if(buttonSoundsOnly && !IsApproved(sound)) return;
        var cue=library!=null?library.Find(sound):null;
        if(cue==null||cue.clips==null||cue.clips.Length==0||effectsPaused&&!cue.menuSound)return;
        double now=Time.realtimeSinceStartupAsDouble;
        if(lastPlayed.TryGetValue(sound,out double previous)&&now-previous<cue.minimumInterval)return;
        var clip=cue.clips[variation.Next(cue.clips.Length)];if(clip==null)return;
        AudioSource source;
        if(cue.menuSound)source=menuSource;
        else
        {
            if(effectSources==null||effectSources.Length==0)return;
            source=effectSources[nextVoice++%effectSources.Length];
        }
        if(source==null||!source.isActiveAndEnabled)return;
        source.Stop();source.clip=clip;source.volume=cue.volume;
        source.pitch=1f+(float)(variation.NextDouble()*2d-1d)*cue.pitchVariation;
        source.timeSamples=Mathf.Clamp(Mathf.RoundToInt(cue.startOffsetSeconds*clip.frequency),0,Mathf.Max(0,clip.samples-1));
        source.Play();lastPlayed[sound]=now;Played?.Invoke(sound);
    }
    public static bool IsApproved(GameSfx sound) => sound == GameSfx.UiClick || sound == GameSfx.PotionThrow || sound == GameSfx.Hit || sound == GameSfx.Coin;
    public void SetEffectsPaused(bool paused)
    {
        if(effectsPaused==paused)return;effectsPaused=paused;
        foreach(var source in effectSources??new AudioSource[0])
            if(source!=null){if(paused)source.Pause();else source.UnPause();}
    }
    private void StopAll()
    {
        if(menuSource!=null)menuSource.Stop();
        foreach(var source in effectSources??new AudioSource[0])if(source!=null)source.Stop();
    }
}
