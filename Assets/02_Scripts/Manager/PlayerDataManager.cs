using System;
using UnityEngine;

/// <summary>
/// 로그인한 플레이어의 데이터를 게임 씬에서 보관하고, 재화 획득을 1초마다 묶어 저장한다.
/// 다른 매니저가 Awake에서 데이터를 읽으므로 가장 먼저 실행된다.
/// </summary>
[DefaultExecutionOrder(-200)]
public class PlayerDataManager : MonoBehaviour
{
    // 기획서가 정한 획득 저장의 최대 지연(초).
    private const float SaveInterval = 1f;

    private const string EditorTestAccountId = "EditorTest";

    [SerializeField] private UpgradeSpecData _upgradeSpecData;
    [SerializeField] private BossBattleData _bossBattleData;

    private float _nextSaveTime;

    public static PlayerDataManager Instance { get; private set; }

    public PlayerData Data { get; private set; }

    private void Awake()
    {
        Instance = this;

        Data = LoginSession.PlayerData;

#if UNITY_EDITOR
        // 게임 씬을 바로 실행했다. 로컬 저장소는 기다림 없이 끝나므로 결과를 바로 꺼낸다.
        if (Data == null)
        {
            Data = new LocalPlayerDataFactory(_upgradeSpecData).Create(EditorTestAccountId);
            Data.LoadAsync(destroyCancellationToken).GetAwaiter().GetResult();
        }
#endif

        if (Data == null)
        {
            Debug.LogError("로그인한 데이터 없이 게임 씬이 열렸습니다.");
            enabled = false;
            return;
        }

        new StartGameUseCase(Data).Execute(
            DateTime.UtcNow,
            TimeSpan.FromSeconds(_bossBattleData.RecoveryDuration));
    }

    private void Update()
    {
        // 메뉴를 열어 게임이 멈춘 동안에도 남은 획득을 저장한다.
        if (Time.unscaledTime < _nextSaveTime)
            return;

        _nextSaveTime = Time.unscaledTime + SaveInterval;

        if (Data.HasUnsavedChanges)
        {
            Data.Save();
        }
    }
}
