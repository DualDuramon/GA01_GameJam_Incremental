using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// PlayerPrefs에 JSON으로 읽고 쓴다. PlayerPrefs와 JSON은 이 클래스만 안다.
/// </summary>
public class PlayerPrefsStore : ISaveStore
{
    public const string OptionKey = "Option";

    private const string BackupSuffix = ".Backup";

    private static readonly JsonSerializerSettings Settings = new()
    {
        DateTimeZoneHandling = DateTimeZoneHandling.Utc,
    };

    // 옵션은 게임 데이터가 아니므로 원본을 남기지 않는다.
    private readonly string[] _gameDataKeys;

    private bool _hasLoggedFailure;

    public string CurrencyKey { get; }
    public string UpgradeKey { get; }
    public string ProgressKey { get; }

    /// <summary>
    /// 옵션에 쓴다. 게임 데이터의 키가 없다.
    /// </summary>
    public PlayerPrefsStore()
    {
        _gameDataKeys = Array.Empty<string>();
    }

    /// <summary>
    /// 이 계정의 게임 데이터에 쓴다.
    /// </summary>
    public PlayerPrefsStore(string accountId)
    {
        CurrencyKey = $"PlayerData.{accountId}.Currency";
        UpgradeKey = $"PlayerData.{accountId}.Upgrade";
        ProgressKey = $"PlayerData.{accountId}.Progress";
        _gameDataKeys = new[] { CurrencyKey, UpgradeKey, ProgressKey };
    }

    /// <summary>
    /// 값이 없거나 형식이 맞지 않으면 false를 돌려준다.
    /// </summary>
    public bool TryRead<T>(string key, out T value) where T : class
    {
        value = null;

        if (!PlayerPrefs.HasKey(key))
            return false;

        try
        {
            value = JsonConvert.DeserializeObject<T>(PlayerPrefs.GetString(key), Settings);
        }
        catch (Exception exception)
        {
            // 손상된 값은 어떤 예외로 나타날지 정해져 있지 않다. 무엇이든 읽지 못한 것으로 본다.
            Debug.LogWarning($"{key}: 저장된 값을 읽지 못했습니다. ({exception.GetType().Name})");
        }

        return value != null;
    }

    /// <summary>
    /// 기록은 Commit이 한다. 쓰지 못했으면 false를 돌려준다.
    /// </summary>
    public bool Write<T>(string key, T value) where T : class
    {
        string json = JsonConvert.SerializeObject(value, Settings);
        return Try(() => PlayerPrefs.SetString(key, json));
    }

    public UniTask FetchAsync(CancellationToken cancellationToken)
    {
        return UniTask.CompletedTask;
    }

    public UniTask<SaveResult> CommitAsync(CancellationToken cancellationToken)
    {
        return UniTask.FromResult(Commit() ? SaveResult.Saved : SaveResult.Failed);
    }

    public bool Commit()
    {
        return Try(PlayerPrefs.Save);
    }

    public void BackUpOriginals()
    {
        foreach (string key in _gameDataKeys)
        {
            if (PlayerPrefs.HasKey(key))
            {
                Try(() => PlayerPrefs.SetString(key + BackupSuffix, PlayerPrefs.GetString(key)));
            }
        }

        Commit();
    }

    private bool Try(Action write)
    {
        try
        {
            write();
            return true;
        }
        catch (PlayerPrefsException exception)
        {
            // 실패하면 계속 다시 저장하므로 한 번만 알린다.
            if (!_hasLoggedFailure)
            {
                _hasLoggedFailure = true;
                Debug.LogWarning($"저장하지 못했습니다. {exception.Message}");
            }

            return false;
        }
    }
}
