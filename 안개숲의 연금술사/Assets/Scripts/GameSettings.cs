using System;
using System.IO;
using UnityEngine;

[Serializable]
public class GameSettingsData
{
    public float masterVolume = 1f;
    public float battleSpeed = 1f;
    public int width = 1920;
    public int height = 1080;
    public bool fullScreen = true;
    public GameSettingsData Copy() => (GameSettingsData)MemberwiseClone();
}

// 세이브 슬롯과 별개인 공통 환경설정이다.
public static class GameSettings
{
    public static string FilePath => Path.Combine(Application.persistentDataPath, "game_settings.json");
    public static GameSettingsData Current { get; private set; }
    public static GameSettingsData Defaults() => new GameSettingsData {
        width = Screen.width, height = Screen.height, fullScreen = Screen.fullScreen, masterVolume = 1f };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Current = Load(); ApplyRuntime(Current, true);
    }
    public static GameSettingsData Load()
    {
        var data = Defaults();
        try { if (File.Exists(FilePath)) data = JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(FilePath)) ?? data; }
        catch (Exception e) { Debug.LogWarning("환경설정을 읽지 못해 기본값을 사용합니다: " + e.Message); }
        data.battleSpeed = BattlePacing.Normalize(data.battleSpeed);
        data.masterVolume = Mathf.Clamp01(data.masterVolume);
        data.width = Mathf.Clamp(data.width, 640, 7680); data.height = Mathf.Clamp(data.height, 360, 4320);
        return data;
    }
    public static bool Save(GameSettingsData data, out string message)
    {
        data = data.Copy(); data.battleSpeed = BattlePacing.Normalize(data.battleSpeed);
        string temp = FilePath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(FilePath)) { File.Copy(temp, FilePath, true); File.Delete(temp); }
            else File.Move(temp, FilePath);
            Current = data.Copy(); ApplyRuntime(Current, false);
            message = "설정을 적용하고 저장했습니다."; return true;
        }
        catch (Exception e) { message = "설정을 저장하지 못했습니다. 다시 시도해주세요."; Debug.LogWarning(message + " " + e.Message); return false; }
    }
    private static void ApplyRuntime(GameSettingsData data, bool initial)
    {
        AudioListener.volume = data.masterVolume;
        // 에디터에서는 데스크톱 해상도를 변경하지 않는다. 빌드에서는 화면 설정도 적용한다.
        if (!Application.isEditor && (!initial || File.Exists(FilePath)))
            Screen.SetResolution(data.width, data.height, data.fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
