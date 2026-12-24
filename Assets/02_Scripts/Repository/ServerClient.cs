using System;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine.Networking;

/// <summary>
/// 서버에 요청을 보내고, 로그인한 계정의 토큰을 메모리에만 갖고 있는다.
/// 로그인할 때마다 새로 만들어야 이전 계정의 저장이 새 계정의 토큰으로 나가지 않는다.
/// 실패하면 ServerException을, 취소되면 OperationCanceledException을 던진다. 시간 초과는 취소가 아니라 실패다.
/// </summary>
public class ServerClient
{
    // 기획서가 정한, 응답을 기다리는 시간(초).
    private const int RequestTimeout = 10;

    // 무료 서버는 요청이 없으면 잠들고, 깨어나는 데 1분쯤 걸린다.
    private const double ReadyTimeout = 90d;
    private const double WakeRetryInterval = 2d;

    private static readonly JsonSerializerSettings Settings = new()
    {
        // 없으면 회복 시각이 PC의 시간대만큼 어긋난다.
        DateTimeZoneHandling = DateTimeZoneHandling.Utc,
    };

    private readonly string _baseUrl;

    private string _accessToken;
    private string _refreshToken;

    /// <summary>
    /// 서버가 한 번이라도 응답했는지.
    /// </summary>
    public bool IsReady { get; private set; }

    public ServerClient(string baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
    }

    public void SetTokens(TokenResponse tokens)
    {
        _accessToken = tokens.AccessToken;
        _refreshToken = tokens.RefreshToken;
    }

    /// <summary>
    /// 잠든 서버가 응답할 때까지 되풀이해 요청한다.
    /// </summary>
    public async UniTaskVoid WakeAsync(CancellationToken cancellationToken)
    {
        while (!IsReady)
        {
            try
            {
                await SendAsync<ServerTimeResponse>(
                    UnityWebRequest.kHttpVerbGET,
                    "/server-time",
                    null,
                    null,
                    cancellationToken);

                IsReady = true;
            }
            catch (ServerException)
            {
                await UniTask.Delay(
                    TimeSpan.FromSeconds(WakeRetryInterval),
                    DelayType.UnscaledDeltaTime,
                    cancellationToken: cancellationToken);
            }
        }
    }

    /// <summary>
    /// 서버가 깨어날 때까지 기다린다. 너무 오래 걸리면 ServerException을 던진다.
    /// </summary>
    public async UniTask WaitUntilReadyAsync(CancellationToken cancellationToken)
    {
        bool isTimedOut = await UniTask
            .WaitUntil(() => IsReady, cancellationToken: cancellationToken)
            .TimeoutWithoutException(TimeSpan.FromSeconds(ReadyTimeout), DelayType.UnscaledDeltaTime);

        if (isTimedOut)
        {
            throw new ServerException(ServerErrorCode.NoResponse, 0);
        }
    }

    /// <summary>
    /// 토큰 없이 보낸다.
    /// </summary>
    public UniTask<T> PostAsync<T>(string path, object body, CancellationToken cancellationToken)
    {
        return SendAsync<T>(UnityWebRequest.kHttpVerbPOST, path, Serialize(body), null, cancellationToken);
    }

    /// <summary>
    /// 토큰을 붙여 보낸다. 만료되었으면 갱신하고 같은 내용을 한 번만 다시 보낸다. 동시에 두 번 부르지 않는다.
    /// </summary>
    public async UniTask<T> SendAuthorizedAsync<T>(
        string method,
        string path,
        object body,
        CancellationToken cancellationToken)
    {
        string json = Serialize(body);

        try
        {
            return await SendAsync<T>(method, path, json, _accessToken, cancellationToken);
        }
        catch (ServerException exception) when (exception.Code == ServerErrorCode.TokenExpired)
        {
            // 갱신이 거절되면 그 예외가 그대로 나간다.
            SetTokens(await PostAsync<TokenResponse>(
                "/auth/refresh",
                new RefreshRequest { RefreshToken = _refreshToken },
                cancellationToken));
        }

        return await SendAsync<T>(method, path, json, _accessToken, cancellationToken);
    }

    private async UniTask<T> SendAsync<T>(
        string method,
        string path,
        string json,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new UnityWebRequest(_baseUrl + path, method, new DownloadHandlerBuffer(), null);
        request.timeout = RequestTimeout;

        if (json != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.SetRequestHeader("Content-Type", "application/json");
        }

        if (accessToken != null)
        {
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");
        }

        try
        {
            await request.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);
        }
        catch (UnityWebRequestException exception)
        {
            throw new ServerException(ReadErrorCode(exception.Text), exception.ResponseCode);
        }

        // 읽지 못한 이유에는 토큰이 섞일 수 있어 남기지 않는다.
        if (!TryDeserialize(request.downloadHandler.text, out T response))
        {
            throw new ServerException(ServerErrorCode.NoResponse, request.responseCode);
        }

        return response;
    }

    /// <summary>
    /// 웹에서는 연결하지 못해도 500으로 보이므로, 상태 코드가 아니라 본문의 code로 구분한다.
    /// </summary>
    private static string ReadErrorCode(string text)
    {
        return TryDeserialize(text, out ServerError error) && !string.IsNullOrEmpty(error.Code)
            ? error.Code
            : ServerErrorCode.NoResponse;
    }

    private static string Serialize(object body)
    {
        return body == null ? null : JsonConvert.SerializeObject(body, Settings);
    }

    private static bool TryDeserialize<T>(string text, out T value)
    {
        value = default;

        if (string.IsNullOrEmpty(text))
            return false;

        try
        {
            value = JsonConvert.DeserializeObject<T>(text, Settings);
        }
        catch (JsonException)
        {
            return false;
        }

        return value != null;
    }
}
