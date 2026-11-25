using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

using TimeRecords = global::Kizamu.Backend.AspNetCore.Application.TimeRecords.TimeRecords;

public sealed class TimeRecordServiceTests
{
    readonly FakeUserTimeRecordStore states = new();
    readonly TimeRecordService tested;
    readonly TimeRecords 本人の記録;
    readonly TimeRecords 別の利用者の記録;

    public TimeRecordServiceTests()
    {
        tested = new(new FakeTimeProvider(), states);
        本人の記録 = tested.For(new("first-user"));
        別の利用者の記録 = tested.For(new("second-user"));
    }

    [Fact]
    public void 一覧を列挙するたびにその利用者が開始した記録だけを保存順に取得できます()
    {
        var 一覧 = 本人の記録.GetRecords();
        var 最初の記録 = 本人の記録.Start();
        別の利用者の記録.Start();

        一覧.Select(it => it.Id).Should().Equal(最初の記録.Id);

        var 次の記録 = tested.For(new("first-user")).Start();

        一覧.Select(it => it.Id).Should().Equal(最初の記録.Id, 次の記録.Id);
    }

    [Fact]
    public void 自分の記録を持つ利用者が他人の記録を終了しようとすると対象が見つからず元の記録が残ります()
    {
        var 他人の記録 = 本人の記録.Start();
        別の利用者の記録.Start();

        var 終了する = () => 別の利用者の記録.End(他人の記録.Id);

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
        本人の記録.GetRecords().Should().Equal(new GetTimeRecordResult(他人の記録.Id, 他人の記録.StartedAt, null));
    }

    [Fact]
    public void 記録を開始していない利用者が一覧を取得すると空の一覧が返り保存先は作成されません()
    {
        本人の記録.GetRecords().Should().BeEmpty();

        states.Find(new("first-user")).Should().BeNull();
    }

    [Fact]
    public void 記録を開始していない利用者が終了を要求すると対象が見つからず保存先は作成されません()
    {
        var 終了する = () => 本人の記録.End(Guid.NewGuid());

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
        states.Find(new("first-user")).Should().BeNull();
    }

    sealed class FakeUserTimeRecordStore : IUserTimeRecordStore
    {
        readonly Dictionary<User, ITimeRecordState> states = [];

        public ITimeRecordState GetOrCreate(User user)
        {
            if (!states.TryGetValue(user, out var state))
                states[user] = state = new FakeTimeRecordState();
            return state;
        }

        public ITimeRecordState? Find(User user) => states.GetValueOrDefault(user);
    }
}
