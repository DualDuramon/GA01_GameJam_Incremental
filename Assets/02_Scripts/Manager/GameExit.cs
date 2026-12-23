using UnityEngine;

/// <summary>
/// 게임 씬을 떠나는 순서를 맡는다. 남은 구슬 지급 → 보스전 패배 처리 → 저장 → 이동.
/// 게임을 멈춘 채 버튼 클릭에서 바로 부른다. UI는 모른다.
/// </summary>
public class GameExit : MonoBehaviour
{
    private const string LoginSceneName = "LoginScene";

    [SerializeField] private ExperienceOrbSpawner _orbSpawner;
    [SerializeField] private BossBattleManager _bossBattleManager;
    [SerializeField] private SceneFader _sceneFader;

    public void ReturnToTitle()
    {
        SaveBeforeLeaving();
        _sceneFader.LoadScene(LoginSceneName);
    }

    /// <summary>
    /// PC 빌드에서는 게임을 끝낸다. 웹과 에디터에서는 끝낼 수 없으므로 저장 성공 여부만 돌려준다.
    /// </summary>
    public bool Quit()
    {
        bool isSaved = SaveBeforeLeaving();

#if UNITY_STANDALONE && !UNITY_EDITOR
        Application.Quit();
#endif

        return isSaved;
    }

    private bool SaveBeforeLeaving()
    {
        _orbSpawner.CollectFlyingOrbs();
        _bossBattleManager.Forfeit();
        return PlayerDataManager.Instance.Data.Save();
    }
}
