using System;

/// <summary>
/// 서버가 거절했거나 연결하지 못했다. 로그에 남아도 되도록 요청 내용, 비밀번호, 토큰은 담지 않는다.
/// </summary>
public class ServerException : Exception
{
    /// <summary>
    /// 서버의 오류 code. 응답이 약속한 형식이 아니면 ServerErrorCode.NoResponse다.
    /// </summary>
    public string Code { get; }

    public ServerException(string code, long httpStatus)
        : base($"서버 요청에 실패했습니다. code={code}, HTTP {httpStatus}")
    {
        Code = code;
    }
}
