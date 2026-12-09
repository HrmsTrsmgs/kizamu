using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

using static Kizamu.Backend.AspNetCore.Infrastructure.Tests.Authentication.AuthenticatedOperationsTestSupport;

/// <summary>ID トークンの検証結果が、作業記録を操作できる利用者を決めることを検証します。</summary>
public sealed class AuthenticatedTimeRecordOperationsProviderTests
{
    /// <summary>二人の記録を別々に準備するメモリ上の保存先です。</summary>
    readonly InMemoryUserTimeRecordRepositoryProvider repositories = new();
    /// <summary>検証を通過した利用者にだけ記録操作を提供する検証対象です。</summary>
    readonly AuthenticatedTimeRecordOperationsProvider tested;

    /// <summary>特定のトークンだけが本人の識別子と有効期限を返す検証結果を用意します。</summary>
    public AuthenticatedTimeRecordOperationsProviderTests()
    {
        tested =
            new(
                CreateVerifier("valid-token", "first-user"),
                new TimeRecordOperationsFactory(TimeProvider.System, repositories, new InMemoryUserProjectRepositoryProvider()));
    }

    /// <summary>有効なトークンで得た操作は、他人の記録を含まず本人の記録だけを返すことを確かめます。</summary>
    [Fact]
    public async Task トークンを検証すると本人の記録だけを取得できます()
    {
        var 本人の記録 = ArrangeForトークンを検証すると本人の記録だけを取得できます("first-user", "second-user");

        var 本人の操作 = await tested.ForTokenAsync("valid-token");

        本人の操作.Should().NotBeNull();
        本人の操作.GetRecords().Should().Equal(new GetTimeRecordResult(本人の記録.Id, 本人の記録.StartedAt, null));
    }

    /// <summary>二人の利用者にそれぞれ別の記録を保存し、トークンが示す本人の記録を返します。</summary>
    TimeRecord ArrangeForトークンを検証すると本人の記録だけを取得できます(string authenticatedUserId, string anotherUserId)
    {
        var record = TimeRecord.Start(DateTimeOffset.UnixEpoch);
        repositories.For(new(authenticatedUserId)).Add(record);
        repositories.For(new(anotherUserId)).Add(TimeRecord.Start(DateTimeOffset.UnixEpoch));
        return record;
    }

    /// <summary>トークンから本人を特定できなければ、記録操作が提供されないことを確かめます。</summary>
    [Fact]
    public async Task 本人を確認できないトークンでは記録操作を取得できません()
    {
        (await tested.ForTokenAsync("invalid-token")).Should().BeNull();
    }
}
