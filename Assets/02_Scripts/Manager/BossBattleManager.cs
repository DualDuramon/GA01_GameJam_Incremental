using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 보스전의 흐름을 한곳에서 진행한다. 진입 → 전투 → 승패 → 복귀를 차례로 기다리며,
/// 그때마다 맵, HUD, 조작 잠금, 보상을 바꾼다. 연출과 보스의 행동은 각 담당에게 맡긴다.
/// </summary>
public class BossBattleManager : MonoBehaviour
{
    [SerializeField] private BossBattleData _data;
    [SerializeField, Min(0f)] private float _resultDuration = 2f;

    [Header("맵")]
    [SerializeField] private StageTransition _transition;
    [SerializeField] private GameObject _normalField;
    [SerializeField] private GameObject _bossField;
    [SerializeField] private MonsterRegistry _monsterRegistry;

    [Header("보스")]
    [SerializeField] private BossMonster _boss;
    [SerializeField] private BossMonsterAI _bossAI;

    [Header("플레이어")]
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private PlayerNormalAttack _playerAttack;
    [SerializeField] private ExperienceOrbSpawner _orbSpawner;

    [Header("HUD")]
    [SerializeField] private GameObject _normalHud;
    [SerializeField] private GameObject _bossHud;
    [SerializeField] private UI_UpgradeBar _upgradeBar;
    [SerializeField] private UI_HpGauge _bossHpGauge;
    [SerializeField] private UI_HpGauge _playerHpGauge;
    [SerializeField] private UI_BossResult _result;

    private bool _isInProgress;

    /// <summary>
    /// 이미 진행 중이거나 회복 중이면 도전할 수 없다.
    /// </summary>
    public bool CanChallenge => !_isInProgress
        && ProgressManager.Instance.Progress.GetRecoveryRemaining(DateTime.UtcNow) <= TimeSpan.Zero;

    public void Challenge()
    {
        if (!CanChallenge)
            return;

        _isInProgress = true;
        RunBattleAsync(destroyCancellationToken).Forget();
    }

    private async UniTaskVoid RunBattleAsync(CancellationToken cancellationToken)
    {
        // 떨어지던 마법을 먼저 없애야 구슬이 새로 나오지 않는다.
        _playerAttack.SetLocked(true);
        _upgradeBar.SetLocked(true);
        _orbSpawner.CollectFlyingOrbs();

        await _transition.PlayAsync(EnterBossField, cancellationToken);

        _playerAttack.SetLocked(false);
        _bossAI.Begin();

        // 운석과 구체의 피해는 Update에서 들어온다. 프레임 끝에 확인해야 동시에 쓰러진 것을 알 수 있다.
        await UniTask.WaitUntil(
            () => _boss.IsDead || _playerHealth.IsDead,
            PlayerLoopTiming.LastPostLateUpdate,
            cancellationToken);

        _playerAttack.SetLocked(true);
        _bossAI.Stop();

        // 동시에 쓰러지면 승리이므로 보스를 먼저 본다.
        if (_boss.IsDead)
        {
            HandleVictory();
        }
        else
        {
            HandleDefeat();
        }

        await UniTask.Delay(TimeSpan.FromSeconds(_resultDuration), cancellationToken: cancellationToken);
        await UniTask.WaitWhile(() => _orbSpawner.HasFlyingOrbs, cancellationToken: cancellationToken);
        await _transition.PlayAsync(EnterNormalField, cancellationToken);

        _playerAttack.SetLocked(false);
        _upgradeBar.SetLocked(false);
        _isInProgress = false;
    }

    private void EnterBossField()
    {
        _normalField.SetActive(false);
        _monsterRegistry.Clear();
        _bossField.SetActive(true);

        _playerHealth.Restore();
        _boss.Revive();
        _bossAI.Prepare();

        // HP 바는 켜질 때 값을 읽으므로 HUD를 마지막에 바꾼다.
        _bossHpGauge.Bind(_boss);
        _playerHpGauge.Bind(_playerHealth);
        _result.Hide();
        _normalHud.SetActive(false);
        _bossHud.SetActive(true);
    }

    private void EnterNormalField()
    {
        _bossField.SetActive(false);
        _monsterRegistry.Clear();
        _normalField.SetActive(true);

        _bossHud.SetActive(false);
        _normalHud.SetActive(true);
    }

    private void HandleVictory()
    {
        // 경험치는 구슬이 도착할 때 들어온다. 여기서는 표시할 합계만 계산한다.
        Experience experience = CurrencyManager.Instance.GetGainAmount(_orbSpawner.GetTotalValue(_boss));
        double jam = _boss.Data.Jam;
        CurrencyManager.Instance.GainJam(jam);

        PlayerProgress progress = ProgressManager.Instance.Progress;
        int previousStage = progress.Stage;
        progress.AdvanceStage();

        _result.ShowVictory(experience, jam, previousStage, progress.Stage);
    }

    private void HandleDefeat()
    {
        ProgressManager.Instance.Progress.StartRecovery(
            DateTime.UtcNow,
            TimeSpan.FromSeconds(_data.RecoveryDuration));

        _result.ShowDefeat();
    }
}
