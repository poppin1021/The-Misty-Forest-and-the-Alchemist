using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 창·슬라이더·드롭다운 모두 Title 씬의 Canvas에 저장되어 있다.
public class TitleSettingsUI : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private CanvasGroup titleMenuInput;
    [SerializeField] private Slider masterVolume;
    [SerializeField] private TMP_Text volumeValue;
    [SerializeField] private Toggle fullscreen;
    [SerializeField] private TMP_Dropdown resolution;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button applyButton;
    [SerializeField] private Button defaultsButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private ControlBindingsUI controlsPanel;
    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    [SerializeField] private TMP_Dropdown battleSpeed;
    private GameSettingsData original;
    private GameObject previousSelection;
    public bool IsOpen => settingsPanel != null && settingsPanel.activeSelf;
    private void Awake()
    {
        closeButton.onClick.AddListener(Close); applyButton.onClick.AddListener(Apply);
        defaultsButton.onClick.AddListener(ResetDefaults);
        masterVolume.onValueChanged.AddListener(PreviewVolume);
        if(controlsButton!=null)controlsButton.onClick.AddListener(OpenControls);
        if (battleSpeed != null) { battleSpeed.ClearOptions(); battleSpeed.AddOptions(new List<string>{"기본 1배","빠르게 1.5배","매우 빠르게 2배"}); }
        settingsPanel.SetActive(false);
    }
    public bool externalEscapeHandling;
    private void Update()
    { if (!externalEscapeHandling && IsOpen && !ControlBindingsUI.BlocksGameplayInput && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close(); }
    public void Open()
    {
        if (IsOpen || SceneTransition.IsTransitioning) return;
        previousSelection = EventSystem.current?.currentSelectedGameObject;
        original = (GameSettings.Current ?? GameSettings.Load()).Copy();
        PopulateResolutions(original); SetControls(original);
        settingsPanel.transform.SetAsLastSibling(); settingsPanel.SetActive(true);
        if (titleMenuInput != null) titleMenuInput.interactable = false;
        messageText.text = "적용을 누르면 다음 실행에도 설정이 유지됩니다.";
        EventSystem.current?.SetSelectedGameObject(masterVolume.gameObject);
    }
    public void OpenControls(){if(resolution.IsExpanded)resolution.Hide();if(battleSpeed!=null&&battleSpeed.IsExpanded)battleSpeed.Hide();controlsPanel?.Open();}
    private void PopulateResolutions(GameSettingsData data)
    {
        resolutions.Clear();
        foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1600,900), new Vector2Int(1920,1080), new Vector2Int(2560,1440) })
            if (size.x <= Screen.currentResolution.width && size.y <= Screen.currentResolution.height) resolutions.Add(size);
        var current = new Vector2Int(data.width, data.height);
        if (!resolutions.Contains(current)) resolutions.Add(current);
        resolutions.Sort((a,b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        resolution.ClearOptions(); var options = new List<string>();
        foreach (var r in resolutions) options.Add(r.x + " × " + r.y);
        resolution.AddOptions(options);
    }
    private void SetControls(GameSettingsData data)
    {
        masterVolume.SetValueWithoutNotify(data.masterVolume); volumeValue.text = Mathf.RoundToInt(data.masterVolume * 100) + "%";
        fullscreen.SetIsOnWithoutNotify(data.fullScreen);
        resolution.SetValueWithoutNotify(Mathf.Max(0,resolutions.IndexOf(new Vector2Int(data.width,data.height))));
        resolution.RefreshShownValue();
        if (battleSpeed != null) { battleSpeed.SetValueWithoutNotify(data.battleSpeed >= 2f ? 2 : data.battleSpeed >= 1.5f ? 1 : 0); battleSpeed.RefreshShownValue(); }
    }
    private void PreviewVolume(float value) { AudioListener.volume = value; volumeValue.text = Mathf.RoundToInt(value * 100) + "%"; }
    public void Apply()
    {
        if (!IsOpen) return;
        var size = resolutions[resolution.value];
        var next = new GameSettingsData { masterVolume=masterVolume.value, fullScreen=fullscreen.isOn, width=size.x, height=size.y, battleSpeed=battleSpeed == null ? 1f : new[]{1f,1.5f,2f}[battleSpeed.value] };
        if (GameSettings.Save(next, out string message)) original = next.Copy();
        messageText.text = message;
    }
    public void ResetDefaults()
    {
        if (!IsOpen) return;
        var data = GameSettings.Defaults(); PopulateResolutions(data); SetControls(data); PreviewVolume(data.masterVolume);
        messageText.text = "기본값으로 바꿨습니다. 적용을 눌러 저장하세요.";
    }
    public void Close()
    {
        if (!IsOpen) return;
        if (resolution.IsExpanded) { resolution.Hide(); return; }
        AudioListener.volume = original.masterVolume; settingsPanel.SetActive(false);
        if (titleMenuInput != null) titleMenuInput.interactable = true;
        EventSystem.current?.SetSelectedGameObject(previousSelection);
    }
}
