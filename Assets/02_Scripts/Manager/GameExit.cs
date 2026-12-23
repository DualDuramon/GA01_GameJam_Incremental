using Cysharp.Threading.Tasks;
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

    /// <summary>
    /// 저장했을 때만 이동한다.
    /// </summary>
    public async UniTask<SaveResult> ReturnToTitleAsync()
    {
        SaveResult result = await SaveBeforeLeavingAsync();

        if (result == SaveResult.Saved)
        {
            LeaveWithoutSaving();
        }

        return result;
    }

    /// <summary>
    /// PC 빌드에서는 저장했을 때 게임을 끝낸다. 웹과 에디터에서는 끝낼 수 없으므로 결과만 돌려준다.
    /// </summary>
    public async UniTask<SaveResult> QuitAsync()
    {
        SaveResult result = await SaveBeforeLeavingAsync();

#if UNITY_STANDALONE && !UNITY_EDITOR
        if (result == SaveResult.Saved)
        {
            Application.Quit();
        }
#endif

        return result;
    }

    /// <summary>
    /// 이미 저장했거나 저장할 수 없을 때 로그인 화면으로 간다. 저장하지 못한 진행은 잃는다.
    /// </summary>
    public void LeaveWithoutSaving()
    {
        _sceneFader.LoadScene(LoginSceneName);
    }

    private UniTask<SaveResult> SaveBeforeLeavingAsync()
    {
        _orbSpawner.CollectFlyingOrbs();
        _bossBattleManager.Forfeit();
        return PlayerDataManager.Instance.SaveBeforeLeavingAsync();
    }
}
