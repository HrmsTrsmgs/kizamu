namespace Kizamu.Backend.AspNetCore.Application;

/// <summary>記録操作で本人を識別する、認証済みの利用者を表します。</summary>
/// <param name="Id">認証で確認した利用者の識別子。</param>
public sealed record User(string Id);
