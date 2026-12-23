using System;
using UnityEngine;

/// <summary>
/// 게임 씬이 열릴 때 저장된 데이터를 불러와 보관하고, 재화 획득을 1초마다 묶어 저장한다.
/// 다른 매니저가 Awake에서 데이터를 읽으므로 가장 먼저 실행된다.
/// </summary>
[DefaultExecutionOrder(-200)]
public class PlayerDataManager : MonoBehaviour
{
    // 기획서가 정한 획득 저장의 최대 지연(초).
    private const float SaveInterval = 1f;

    [SerializeField] private UpgradeSpecData _upgradeSpecData;
    [SerializeField] private BossBattleData _bossBattleData;

    private float _nextSaveTime;

    public static PlayerDataManager Instance { get; private set; }

    public PlayerData Data { get; private set; }

    private void Awake()
    {
        Instance = this;

        var store = new PlayerPrefsStore();
        Data = new PlayerData(
            new LocalCurrencyRepository(store),
            new LocalUpgradeRepository(store, _upgradeSpecData),
            new LocalProgressRepository(store),
            store);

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
