/// <summary>
/// 로그인한 플레이어의 데이터와 서버 시각을 로그인 씬에서 게임 씬으로 넘긴다. 로그인하지 않았으면 둘 다 null이다.
/// </summary>
public static class LoginSession
{
    public static PlayerData PlayerData { get; set; }
    public static GameClock Clock { get; set; }
}
