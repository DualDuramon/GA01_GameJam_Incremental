using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 재화, 강화, 진행을 서버에서 요청 하나로 읽고 쓴다. 그래야 일부만 저장되는 일이 없다.
/// 강화 기획 데이터도 서버에서 받는다. 받은 값이 이상하면 처음 상태로 시작하지 않도록 null 대신 예외를 던진다.
/// </summary>
public class ServerPlayerDataRepository
    : ICurrencyRepository, IUpgradeRepository, IProgressRepository, ISaveStore
{
    private const string PlayerDataPath = "/player-data";
    private const string UpgradeSpecPath = "/upgrade-spec";

    private readonly ServerClient _client;
    private readonly GameClock _clock;

    // 저장소마다 쓴 값을 모아 CommitAsync가 한 번에 보낸다.
    private readonly ServerPlayerData _writing = new();

    private UpgradeSpec _spec;
    private ServerPlayerData _fetched;

    public ServerPlayerDataRepository(ServerClient client, GameClock clock)
    {
        _client = client;
        _clock = clock;
    }

    /// <summary>
    /// 강화 기획 데이터와 플레이어 데이터를 차례로 받는다. 토큰 갱신이 겹치지 않도록 동시에 보내지 않는다.
    /// </summary>
    public async UniTask FetchAsync(CancellationToken cancellationToken)
    {
        ServerUpgradeSpec spec = await _client.SendAuthorizedAsync<ServerUpgradeSpec>(
            UnityWebRequest.kHttpVerbGET,
            UpgradeSpecPath,
            null,
            cancellationToken);

        ServerPlayerDataResponse response = await _client.SendAuthorizedAsync<ServerPlayerDataResponse>(
            UnityWebRequest.kHttpVerbGET,
            PlayerDataPath,
            null,
            cancellationToken);

        _spec = spec.ToSpec();
        _clock.Sync(response.ServerTime);
        _fetched = response;
    }

    // 이름과 인자가 같고 돌려주는 타입만 달라, 두 LoadAsync는 인터페이스를 밝혀 구현한다.
    UniTask<Wallet> ICurrencyRepository.LoadAsync(CancellationToken cancellationToken)
    {
        return UniTask.FromResult(_fetched.Currency.ToWallet());
    }

    UniTask<PlayerProgress> IProgressRepository.LoadAsync(CancellationToken cancellationToken)
    {
        return UniTask.FromResult(_fetched.Progress.ToProgress());
    }

    public UniTask<UpgradeLevels> LoadLevelsAsync(CancellationToken cancellationToken)
    {
        return UniTask.FromResult(_fetched.Upgrades.ToLevels(_spec.MagicStages.Length));
    }

    public UpgradeSpec LoadSpec()
    {
        return _spec;
    }

    public bool Save(Wallet wallet)
    {
        _writing.Currency = ServerCurrency.From(wallet);
        return true;
    }

    public bool SaveLevels(UpgradeLevels levels)
    {
        _writing.Upgrades = ServerUpgrades.From(levels);
        return true;
    }

    public bool Save(PlayerProgress progress)
    {
        _writing.Progress = ServerProgress.From(progress);
        return true;
    }

    public async UniTask<SaveResult> CommitAsync(CancellationToken cancellationToken)
    {
        try
        {
            SaveResponse response = await _client.SendAuthorizedAsync<SaveResponse>(
                UnityWebRequest.kHttpVerbPUT,
                PlayerDataPath,
                _writing,
                cancellationToken);

            _clock.Sync(response.SavedAt);
            return SaveResult.Saved;
        }
        catch (ServerException exception)
        {
            Debug.LogWarning($"저장하지 못했습니다. {exception.Message}");

            return exception.Code switch
            {
                ServerErrorCode.SessionExpired or ServerErrorCode.InvalidToken => SaveResult.SessionExpired,
                ServerErrorCode.InvalidPlayerData or ServerErrorCode.InvalidRequest => SaveResult.Rejected,
                _ => SaveResult.Failed,
            };
        }
    }

    public void BackUpOriginals()
    {
        throw new NotSupportedException("서버의 데이터는 읽지 못해도 처음 상태로 시작하지 않는다.");
    }
}
