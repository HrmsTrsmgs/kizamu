using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Infrastructure.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

public sealed class DatabaseTimeRecordRepositoryTests
{
    [Trait("Category", "Integration")]
    [Fact(Skip = "保存先の接続方法とテスト領域の隔離・破棄を整え、DB実装のRedに着手するときに解除する")]
    public void 未終了の記録を保存すると同じ保存先を使う別のインスタンスから復元できます()
    {
        const string 保存先 = "test-storage";
        var 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
        var 開始時刻 = new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
        var 書き込み側 = new DatabaseTimeRecordRepository(保存先);
        書き込み側.Add(new TimeRecord(記録ID, 開始時刻, null));

        var 読み取り側 = new DatabaseTimeRecordRepository(保存先);
        var 復元された記録 = 読み取り側.CopyAll().Should().ContainSingle().Which;
        復元された記録.Id.Should().Be(記録ID);
        復元された記録.StartedAt.Should().Be(開始時刻);
        復元された記録.EndedAt.Should().BeNull();
    }
}
