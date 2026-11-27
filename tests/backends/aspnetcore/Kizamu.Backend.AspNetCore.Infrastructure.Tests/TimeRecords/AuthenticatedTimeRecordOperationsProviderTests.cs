using AwesomeAssertions;
using Google.Apis.Auth;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class AuthenticatedTimeRecordOperationsProviderTests
{
    readonly TimeRecordOperationsFactory timeRecords = new(TimeProvider.System, new InMemoryUserTimeRecordRepositoryProvider());
    readonly AuthenticatedTimeRecordOperationsProvider tested;

    public AuthenticatedTimeRecordOperationsProviderTests()
    {
        tested =
            new(
                new(
                    token => Task.FromResult(
                        new JsonWebToken.Payload
                        {
                            Subject = token == "valid-token" ? "first-user" : null,
                            ExpirationTimeSeconds = DateTimeOffset.MaxValue.ToUnixTimeSeconds()
                        }),
                    TimeProvider.System),
                timeRecords);
    }

    [Fact]
    public async Task トークンを検証すると本人の記録だけを取得できます()
    {
        var 本人の記録 = timeRecords.For(new("first-user")).Start();
        timeRecords.For(new("second-user")).Start();

        var 本人の操作 = await tested.ForTokenAsync("valid-token");

        本人の操作.Should().NotBeNull();
        本人の操作.GetRecords().Select(it => it.Id).Should().Equal(本人の記録.Id);
    }

    [Fact]
    public async Task 本人を確認できないトークンでは記録操作を取得できません()
    {
        (await tested.ForTokenAsync("invalid-token")).Should().BeNull();
    }
}
