using System;
using Newtonsoft.Json;
using UnityEngine.Scripting;

// 서버와 주고받는 형식. 플레이어 데이터는 ServerPlayerData, 강화 기획 데이터는 ServerUpgradeSpec에 있다.
// 웹 빌드에서 지워지면 값을 읽지 못하므로 모두 Preserve를 붙인다.

/// <summary>
/// 게임이 구분하는 오류 code. 나머지는 모두 일반 실패로 다룬다.
/// </summary>
public static class ServerErrorCode
{
    public const string EmptyField = "EMPTY_FIELD";
    public const string InvalidEmail = "INVALID_EMAIL";
    public const string InvalidPasswordLength = "INVALID_PASSWORD_LENGTH";
    public const string EmailTaken = "EMAIL_TAKEN";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";

    public const string TokenExpired = "TOKEN_EXPIRED";
    public const string InvalidToken = "INVALID_TOKEN";
    public const string SessionExpired = "SESSION_EXPIRED";

    public const string InvalidRequest = "INVALID_REQUEST";
    public const string InvalidPlayerData = "INVALID_PLAYER_DATA";

    /// <summary>
    /// 서버가 보낸 값이 아니다. 연결하지 못했거나 응답을 읽을 수 없을 때 게임이 붙인다.
    /// </summary>
    public const string NoResponse = "NO_RESPONSE";
}

[Preserve]
public class ServerError
{
    [JsonProperty("code")] public string Code;
}

/// <summary>
/// 가입과 로그인이 함께 쓴다. 비밀번호가 들어 있으므로 로그에 남기지 않는다.
/// </summary>
[Preserve]
public class AccountRequest
{
    [JsonProperty("email")] public string Email;
    [JsonProperty("password")] public string Password;
}

[Preserve]
public class SignUpResponse
{
    [JsonProperty("email")] public string Email;
}

[Preserve]
public class RefreshRequest
{
    [JsonProperty("refresh_token")] public string RefreshToken;
}

[Preserve]
public class TokenResponse
{
    [JsonProperty("access_token", Required = Required.Always)] public string AccessToken;
    [JsonProperty("refresh_token", Required = Required.Always)] public string RefreshToken;
}

[Preserve]
public class LoginResponse : TokenResponse
{
    [JsonProperty("account_id", Required = Required.Always)] public string AccountId;
}

[Preserve]
public class ServerTimeResponse
{
    [JsonProperty("server_time", Required = Required.Always)] public DateTime ServerTime;
}

[Preserve]
public class SaveResponse
{
    [JsonProperty("saved_at", Required = Required.Always)] public DateTime SavedAt;
}
