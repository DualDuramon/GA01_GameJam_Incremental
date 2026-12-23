using System;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// PlayerPrefs에 JSON으로 읽고 쓴다. PlayerPrefs와 JSON은 이 클래스만 안다.
/// </summary>
public class PlayerPrefsStore : ISaveStore
{
    public const string CurrencyKey = "PlayerData.Currency";
    public const string UpgradeKey = "PlayerData.Upgrade";
    public const string ProgressKey = "PlayerData.Progress";
    public const string OptionKey = "Option";

    private const string BackupSuffix = ".Backup";

    // 옵션은 게임 데이터가 아니므로 원본을 남기지 않는다.
    private static readonly string[] GameDataKeys = { CurrencyKey, UpgradeKey, ProgressKey };

    private static readonly JsonSerializerSettings Settings = new()
    {
        DateTimeZoneHandling = DateTimeZoneHandling.Utc,
    };

    private bool _hasLoggedFailure;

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
            Debug.LogWarning($"{key}: 저장된 값을 읽지 못했습니다. {exception.Message}");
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

    public bool Commit()
    {
        return Try(PlayerPrefs.Save);
    }

    public void BackUpOriginals()
    {
        foreach (string key in GameDataKeys)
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
            // 실패하면 1초마다 다시 저장하므로 한 번만 알린다.
            if (!_hasLoggedFailure)
            {
                _hasLoggedFailure = true;
                Debug.LogWarning($"저장하지 못했습니다. {exception.Message}");
            }

            return false;
        }
    }
}
