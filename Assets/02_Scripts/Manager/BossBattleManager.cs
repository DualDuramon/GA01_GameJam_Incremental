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
    [SerializeField] private FieldManager _fieldManager;

    [Header("보스")]
    [SerializeField] private BossMonster _boss;
    [SerializeField] private BossMonsterAI _bossAI;

    [Header("플레이어")]
    [SerializeField] private PlayerHealth _playerHealth;
    [SerializeField] private PlayerNormalAttack _playerAttack;
    [SerializeField] private CompanionManager _companionManager;
    [SerializeField] private ExperienceOrbSpawner _orbSpawner;
    [Tooltip("쓰러진 마법사를 감싸는 이펙트. 평소에는 꺼 둔다.")]
    [SerializeField] private GameObject _playerDefeatEffect;

    [Header("HUD")]
    [SerializeField] private GameObject _normalHud;
    [SerializeField] private GameObject _bossHud;
    [SerializeField] private UI_UpgradeBar _upgradeBar;
    [SerializeField] private UI_HpGauge _bossHpGauge;
    [SerializeField] private UI_HpGauge _playerHpGauge;
    [SerializeField] private UI_BossResult _result;

    private bool _isInProgress;

    /// <summary>
    /// 이미 진행 중이거나, 소탕 전환 중이거나, 회복 중이면 도전할 수 없다.
    /// </summary>
    public bool CanChallenge => !_isInProgress
        && _fieldManager.IsHunting
        && ProgressManager.Instance.Progress.GetRecoveryRemaining(PlayerDataManager.Instance.UtcNow) <= TimeSpan.Zero;

    /// <summary>
    /// 보스가 움직이기 시작한 뒤부터 승패가 정해질 때까지 true다.
    /// </summary>
    public bool IsFighting => ProgressManager.Instance.Progress.IsInBossBattle;

    public void Challenge()
    {
        if (!CanChallenge)
            return;

        _isInProgress = true;
        RunBattleAsync(destroyCancellationToken).Forget();
    }

    /// <summary>
    /// 싸우는 중에 나가면 패배로 저장한다. 진입 전환 중이거나 승패가 정해진 뒤에는 아무것도 하지 않는다.
    /// 결과 화면을 띄우거나 전투를 멈추지 않으므로, 게임을 멈춘 채 씬을 떠날 때만 부른다.
    /// </summary>
    public void Forfeit()
    {
        if (!IsFighting)
            return;

        SaveDefeat();
    }

    private async UniTaskVoid RunBattleAsync(CancellationToken cancellationToken)
    {
        _fieldManager.StopHunting();

        // 떨어지던 마법과 동료의 공격을 먼저 없애야 구슬이 새로 나오지 않는다.
        _playerAttack.SetLocked(true);
        _companionManager.SetLocked(true);
        _upgradeBar.SetLocked(true);
        _orbSpawner.CollectFlyingOrbs();

        await _transition.PlayAsync(EnterBossField, cancellationToken);

        _playerAttack.SetLocked(false);
        _companionManager.SetLocked(false);

        // 싸우다 게임이 꺼져도 패배로 처리할 수 있도록 보스가 움직이기 전에 저장한다.
        ProgressManager.Instance.BeginBossBattle();
        _bossAI.Begin();

        // 피해는 Update와 LateUpdate(검기)에서 들어온다. 프레임 끝에 확인해야 동시에 쓰러진 것을 알 수 있다.
        await UniTask.WaitUntil(
            () => _boss.IsDead || _playerHealth.IsDead,
            PlayerLoopTiming.LastPostLateUpdate,
            cancellationToken);

        _playerAttack.SetLocked(true);
        _companionManager.SetLocked(true);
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
        _companionManager.SetLocked(false);
        _upgradeBar.SetLocked(false);
        _isInProgress = false;
        _fieldManager.StartHunting();
    }

    private void EnterBossField()
    {
        // 명단을 비운 뒤에 보스가 등록되어야 한다.
        _fieldManager.ChangeField(false);

        _playerHealth.Restore();
        _boss.Revive();
        _bossAI.Prepare();

        // HP 바는 켜질 때 값을 읽으므로 HUD를 마지막에 바꾼다.
        _bossHpGauge.Bind(_boss);
        _playerHpGauge.Bind(_playerHealth);
        _result.Hide();
        _normalHud.SetActive(false);
        _bossHud.SetActive(true);

        SoundManager.Instance.PlayBgm(BgmType.Boss);
    }

    private void EnterNormalField()
    {
        // 패배하면 보스가 살아 있으므로 직접 끈다.
        _boss.gameObject.SetActive(false);
        _playerDefeatEffect.SetActive(false);
        _fieldManager.ChangeField(true);

        _bossHud.SetActive(false);
        _normalHud.SetActive(true);

        SoundManager.Instance.PlayBgm(BgmType.InGame);
    }

    private void HandleVictory()
    {
        // 보유량은 구슬이 도착할 때 오르지만, 게임이 꺼져도 잃지 않도록 합계를 지금 저장한다.
        Experience experience = CurrencyManager.Instance.GetGainAmount(_orbSpawner.GetTotalValue(_boss));
        double jam = _boss.Data.Jam;
        PlayerProgress progress = ProgressManager.Instance.Progress;
        int previousStage = progress.Stage;

        ProgressManager.Instance.WinBossBattle(experience, jam);

        _result.ShowVictory(experience, jam, previousStage, progress.Stage);
    }

    private void HandleDefeat()
    {
        SaveDefeat();
        _playerDefeatEffect.SetActive(true);
        _result.ShowDefeat();
    }

    private void SaveDefeat()
    {
        ProgressManager.Instance.LoseBossBattle(TimeSpan.FromSeconds(_data.RecoveryDuration));
    }
}
