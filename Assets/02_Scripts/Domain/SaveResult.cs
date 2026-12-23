/// <summary>
/// 저장을 한 번 보낸 결과.
/// </summary>
public enum SaveResult
{
    Saved,

    /// <summary>
    /// 연결하지 못했거나 서버가 처리하지 못했다. 다시 보내면 될 수 있다.
    /// </summary>
    Failed,

    /// <summary>
    /// 값이 허용 범위를 벗어났다. 같은 값은 다시 보내도 거부된다.
    /// </summary>
    Rejected,

    /// <summary>
    /// 다시 로그인하기 전까지 저장할 수 없다.
    /// </summary>
    SessionExpired,
}
