using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

public sealed class TimeRecordListViewTests : IDisposable
{
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    readonly BunitContext context = new();

    public TimeRecordListViewTests()
    {
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(開始時刻.AddHours(2)));
    }

    [Fact]
    public void 記録一覧には渡された順に各記録の開始時刻を表示します()
    {
        var tested =
            context.Render<TimeRecordListView>(
                parameters => parameters.Add(
                    it => it.Records,
                    [TimeRecord.Start(開始時刻.AddHours(1)), TimeRecord.Start(開始時刻)]));

        var 開始時刻の表示 =
            from item in tested.FindAll("ul[aria-label='作業記録一覧'] li")
            select item.QuerySelector("time")?.TextContent;
        開始時刻の表示.Should().Equal("2026/08/01 19:00", "2026/08/01 18:00");
    }

    public void Dispose() => context.Dispose();
}
