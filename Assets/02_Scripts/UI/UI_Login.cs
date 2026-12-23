using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로그인 화면의 시작과 설정 버튼. 저장된 데이터는 게임 씬이 열리면서 읽는다.
/// 입력창과 나머지 버튼은 배치만 되어 있고 아직 연결하지 않았다.
/// </summary>
public class UI_Login : MonoBehaviour
{
    private const string GameSceneName = "GameScene";

    [SerializeField] private Button _startButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private SceneFader _sceneFader;
    [SerializeField] private UI_OptionPanel _optionPanel;

    private void Awake()
    {
        _startButton.onClick.AddListener(() => _sceneFader.LoadScene(GameSceneName));
        _settingsButton.onClick.AddListener(_optionPanel.Open);
    }
}
