using AwesomeAssertions;
using Google.Apis.Auth;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Backend.AspNetCore.Infrastructure.Projects;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class AuthenticatedTimeRecordOperationsProviderTests
{
    readonly InMemoryUserTimeRecordRepositoryProvider repositories = new();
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
                new TimeRecordOperationsFactory(TimeProvider.System, repositories, new InMemoryUserProjectRepositoryProvider()));
    }

    [Fact]
    public async Task トークンを検証すると本人の記録だけを取得できます()
    {
        var 本人の記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);
        repositories.For(new("first-user")).Add(本人の記録);
        repositories.For(new("second-user")).Add(TimeRecord.Start(DateTimeOffset.UnixEpoch));

        var 本人の操作 = await tested.ForTokenAsync("valid-token");

        本人の操作.Should().NotBeNull();
        本人の操作.GetRecords().Should().Equal(new GetTimeRecordResult(本人の記録.Id, 本人の記録.StartedAt, null));
    }

    [Fact]
    public async Task 本人を確認できないトークンでは記録操作を取得できません()
    {
        (await tested.ForTokenAsync("invalid-token")).Should().BeNull();
    }
}
