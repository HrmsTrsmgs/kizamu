using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

/// <summary>開始・終了・時刻修正・一覧取得に伴う保存操作と、結果に含まれる識別子・時刻・失敗理由を検証します。</summary>
public sealed class TimeRecordOperationsTests
{
    /// <summary>最も早い記録の開始に使用する基準時刻です。</summary>
    static readonly DateTimeOffset 早い時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>最初の開始時刻とは別の開始や終了要求を識別する中間の時刻です。</summary>
    static readonly DateTimeOffset 中間の時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    /// <summary>中間の開始時刻より後の終了要求を表す基準時刻です。</summary>
    static readonly DateTimeOffset 遅い時刻 = new(2026, 8, 1, 11, 0, 0, TimeSpan.Zero);
    /// <summary>各操作が参照する現在時刻をテストから制御します。</summary>
    readonly FakeTimeProvider timeProvider = new(早い時刻);
    /// <summary>指定した保存操作だけを受け付け、受け渡された記録の内容を観測する保存先です。</summary>
    readonly Mock<ITimeRecordRepository> repository = new(MockBehavior.Strict);
    /// <summary>記録操作に渡すプロジェクト保存先の代役です。</summary>
    readonly Mock<IProjectRepository> projects = new(MockBehavior.Strict);
    /// <summary>制御可能な時計と保存先に対する作業記録操作です。</summary>
    readonly TimeRecordOperations tested;
    /// <summary>保存先への更新後の記録です。呼び出し側への戻り値と照合します。</summary>
    readonly List<TimeRecord> 更新後の記録 = [];
    /// <summary>作業の開始時に保存先へ追加された記録を呼び出し順に保持します。</summary>
    readonly List<TimeRecord> 追加された記録 = [];
    /// <summary>二件の一覧を用意するときに使う、開始時刻が早い記録です。</summary>
    readonly TimeRecord 最初の記録 = TimeRecord.Start(早い時刻);
    /// <summary>最初の記録とは異なる識別子と開始時刻を持つ、二件目の記録です。</summary>
    readonly TimeRecord 次の記録 = TimeRecord.Start(中間の時刻);

    /// <summary>プロジェクトに属する記録を用意する場合の所属先です。</summary>
    readonly Project 開発 = new("開発", "project");

    /// <summary>テストごとの時計と保存先を組み合わせて記録操作を構成します。</summary>
    public TimeRecordOperationsTests()
    {
        Arrange保存済みの一覧([]);
        tested = new(timeProvider, repository.Object, projects.Object);
    }

    /// <summary>二回の開始要求の間で時計を進めると、それぞれの要求時点の時刻が結果に入ることを確かめます。</summary>
    [Fact]
    public void 記録を二回開始するとそれぞれの開始時点の現在時刻が返ります()
    {
        Arrange記録を追加できる保存先();

        tested.Start().StartedAt.Should().Be(早い時刻);

        timeProvider.SetUtcNow(中間の時刻);
        tested.Start().StartedAt.Should().Be(中間の時刻);
    }

    /// <summary>各開始結果の識別子・開始時刻が保存された記録と一致し、終了時刻は未設定であることを確かめます。</summary>
    [Fact]
    public void 記録を開始するたびに返した識別子と開始時刻を持つ終了時刻未設定の記録を保存します()
    {
        Arrange記録を追加できる保存先();

        var first = tested.Start();
        timeProvider.SetUtcNow(中間の時刻);
        var second = tested.Start();

        追加された記録.Should().Equal(
            new TimeRecord(first.Id, first.StartedAt, null),
            new TimeRecord(second.Id, second.StartedAt, null));
    }

    /// <summary>未指定の記録がある状態で未指定の記録を開始すると、一覧に識別子が異なる進行中の記録が二件あることを確かめます。</summary>
    [Fact]
    public void 未指定の記録中にもう一件未指定で開始すると両方の記録を進行中として取得できます()
    {
        ArrangeFor未指定の記録中にもう一件未指定で開始すると両方の記録を進行中として取得できます(最初の記録);

        var 開始結果 = tested.Start();
        var 一覧 = tested.GetRecords();

        開始結果.Id.Should().NotBe(最初の記録.Id);
        追加された記録.Should().ContainSingle().Which.Project.Should().BeNull();
        一覧.Select(it => it.Id).Should().BeEquivalentTo<Guid>([最初の記録.Id, 開始結果.Id]);
        一覧.Should().OnlyContain(it => it.EndedAt == null);
    }

    /// <summary>進行中の既存記録と今回追加された記録を同じ一覧から取得できるようにします。</summary>
    /// <param name="record">今回の開始要求より前に保存された未指定の進行中記録。</param>
    void ArrangeFor未指定の記録中にもう一件未指定で開始すると両方の記録を進行中として取得できます(TimeRecord record)
    {
        Arrange保存済みの一覧(追加された記録.Prepend(record));
        Arrange開始要求(中間の時刻);
    }

    /// <summary>プロジェクト未指定の終了済み記録があっても、新しい未指定の記録を一件追加できることを確かめます。</summary>
    [Fact]
    public void 未指定の終了済み記録があっても未指定で再び記録を開始できます()
    {
        Arrange保存済みの一覧([最初の記録.End(中間の時刻)]);
        Arrange開始要求(遅い時刻);

        tested.Start();

        var 開始された記録 = 追加された記録.Should().ContainSingle().Which;
        開始された記録.Project.Should().BeNull();
        開始された記録.IsRecording.Should().BeTrue();
    }

    /// <summary>同じプロジェクトで記録中の場合、開始要求を競合として拒否し、新しい記録を追加しないことを確かめます。</summary>
    [Fact]
    public void 記録中のプロジェクトでは二件目を開始できません()
    {
        const string 開発の識別子 = "development";
        Arrange進行中のプロジェクト記録(
            記録中: new("開発（旧名）", 開発の識別子), 登録済み: [new("開発", 開発の識別子)]);

        var 開始する = () => tested.Start(開発の識別子);

        開始する.Should().ThrowExactly<TimeRecordAlreadyRecordingException>();
        追加された記録.Should().BeEmpty();
    }

    /// <summary>別のプロジェクトで記録中でも、開始要求で指定したプロジェクトの記録を一件追加することを確かめます。</summary>
    [Fact]
    public void 別のプロジェクトが記録中でも指定したプロジェクトの記録を開始できます()
    {
        var 開発 = new Project("開発", "development");
        var 資料作成 = new Project("資料作成", "documentation");
        Arrange進行中のプロジェクト記録(記録中: 開発, 登録済み: [開発, 資料作成]);

        tested.Start(資料作成.Id);

        追加された記録.Select(it => it.Project?.Id).Should().Equal(資料作成.Id);
    }

    /// <summary>プロジェクトの終了済み記録があっても、同じプロジェクトの新しい記録を一件追加できることを確かめます。</summary>
    [Fact]
    public void 終了済みの記録があるプロジェクトで再び記録を開始できます()
    {
        var 開発 = new Project("開発", "development");
        var 終了済みの記録 = TimeRecord.Start(早い時刻, 開発).End(中間の時刻);
        ArrangeFor終了済みの記録があるプロジェクトで再び記録を開始できます(開発, 終了済みの記録);

        tested.Start(開発.Id);

        var 開始された記録 = 追加された記録.Should().ContainSingle().Which;
        開始された記録.Project?.Id.Should().Be(開発.Id);
        開始された記録.IsRecording.Should().BeTrue();
    }

    /// <summary>登録済みプロジェクトと保存済み記録を用意し、開始要求による記録の追加を観測できるようにします。</summary>
    /// <param name="project">本人の登録済みプロジェクトであり、新たな開始を要求する所属先。</param>
    /// <param name="record">同じプロジェクトに属する既存の終了済み記録。</param>
    void ArrangeFor終了済みの記録があるプロジェクトで再び記録を開始できます(Project project, TimeRecord record)
    {
        projects.SetupGet(it => it.All).Returns([project]);
        Arrange保存済みの一覧([record]);
        Arrange開始要求(遅い時刻);
    }

    /// <summary>記録の開始とそれより後の終了要求を表す二組の時刻です。</summary>
    public static TheoryData<DateTimeOffset, DateTimeOffset> 記録中の開始時刻と要求時刻 =>
    [
        (早い時刻, 中間の時刻),
        (中間の時刻, 遅い時刻),
    ];

    /// <summary>終了時に一度だけ対象が更新され、識別子と開始時刻を保って指定した終了時刻が保存・返却されることを確かめます。</summary>
    /// <param name="startedAt">保存済み記録の開始時刻。</param>
    /// <param name="requestedAt">終了要求時の時計が返す時刻。</param>
    [Theory]
    [MemberData(nameof(記録中の開始時刻と要求時刻))]
    public void 先に保存した記録を終了すると一度だけ更新し識別子と開始時刻と今回の終了時刻を保存して返します(
        DateTimeOffset startedAt, DateTimeOffset requestedAt)
    {
        var 記録 = Arrange終了対象の記録(startedAt, requestedAt);

        tested.End(記録.Id).Should().Be(new EndTimeRecordResult(記録.Id, startedAt, requestedAt));
        repository.ShouldHaveReceivedUpdateRequest(記録.Id, Times.Once());
        更新後の記録.Should().Equal(new TimeRecord(記録.Id, startedAt, requestedAt));
    }

    /// <summary>プロジェクトに属する記録の終了結果も、現在の契約の識別子・開始時刻・終了時刻を返すことを確かめます。</summary>
    [Fact]
    public void プロジェクトに属する記録を終了しても結果には識別子と時刻が返ります()
    {
        var 記録 = Arrange終了対象の記録(早い時刻, 遅い時刻, project: 開発);

        tested.End(記録.Id).Should().Be(new EndTimeRecordResult(記録.Id, 早い時刻, 遅い時刻));
    }

    /// <summary>終了済みの記録を再び終了しようとしたとき、Application の終了済み例外で通知することを確かめます。</summary>
    [Fact]
    public void 終了済みの記録の終了を要求すると終了済みの例外が投げられます()
    {
        var 記録 = Arrange終了対象の記録(早い時刻, 遅い時刻, endedAt: 中間の時刻);

        var 終了する = () => tested.End(記録.Id);

        終了する.Should().ThrowExactly<Kizamu.Backend.AspNetCore.Application.TimeRecords.TimeRecordAlreadyEndedException>();
    }

    /// <summary>終了要求の識別子が見つからない場合、記録の不在を示す例外が呼び出し側へ届くことを確かめます。</summary>
    [Fact]
    public void 保存先にない記録の終了を要求するとTimeRecordNotFoundExceptionが投げられます()
    {
        var id = Arrange保存先にない記録の識別子();

        var 終了する = () => tested.End(id);

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    /// <summary>本人の保存先で指定した完了記録の識別子と所属を保ち、開始・終了時刻を両方更新することを確かめます。</summary>
    [Fact]
    public void 完了記録の時刻を修正すると同じ識別子と所属で指定した開始時刻と終了時刻を保存します()
    {
        var 記録 = Arrange保存済みの更新対象の記録(早い時刻, 中間の時刻, 開発);
        var 修正後の開始時刻 = 早い時刻.AddMinutes(-15);
        var 修正後の終了時刻 = 中間の時刻.AddMinutes(20);

        tested.CorrectTimes(記録.Id, 修正後の開始時刻, 修正後の終了時刻);

        更新後の記録.Should().Equal(new TimeRecord(記録.Id, 修正後の開始時刻, 修正後の終了時刻, 開発));
    }

    /// <summary>本人の進行中記録の開始時刻を修正し、識別子と所属を保って記録中のまま保存することを確かめます。</summary>
    [Fact]
    public void 進行中記録の開始時刻を修正すると同じ識別子と所属で記録中のまま保存します()
    {
        var 記録 = Arrange保存済みの更新対象の記録(早い時刻, null, 開発);
        var 修正後の開始時刻 = 早い時刻.AddMinutes(-15);

        tested.CorrectStartTime(記録.Id, 修正後の開始時刻);

        var 保存された記録 = 更新後の記録.Should().ContainSingle().Which;
        保存された記録.Should().Be(new TimeRecord(記録.Id, 修正後の開始時刻, null, 開発));
        保存された記録.IsRecording.Should().BeTrue();
    }

    /// <summary>本人の保存先に時刻修正の対象がない場合、記録の不在を示す例外が呼び出し側へ届くことを確かめます。</summary>
    [Fact]
    public void 本人の保存先にない記録の時刻修正を要求するとTimeRecordNotFoundExceptionが投げられます()
    {
        var id = Arrange保存先にない記録の識別子();

        var 時刻を修正する = () => tested.CorrectTimes(id, 早い時刻, 中間の時刻);

        時刻を修正する.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    /// <summary>修正後の期間が同じプロジェクトの別の完了記録と一部重なる場合、重複を通知し、修正を保存しないことを確かめます。</summary>
    [Fact]
    public void 時刻修正で同じプロジェクトの別の完了記録と一部重なると重複を通知し元の記録を変更しません()
    {
        var (修正対象, 次の完了記録) = Arrange修正対象と次の完了記録(開発, 開発);
        var 修正後の終了時刻 = 次の完了記録.StartedAt.AddMinutes(15);

        var 時刻を修正する = () => tested.CorrectTimes(修正対象.Id, 早い時刻, 修正後の終了時刻);

        時刻を修正する.Should().ThrowExactly<TimeRecordOverlapException>();
        更新後の記録.Should().BeEmpty();
    }

    /// <summary>後の完了記録の開始時刻を同じプロジェクトの先の完了記録に重なるよう修正すると、重複を通知し保存しないことを確かめます。</summary>
    [Fact]
    public void 後の完了記録の開始時刻を同じプロジェクトの先の完了記録と重なるよう修正すると重複を通知し保存しません()
    {
        var (先の終了時刻, 修正対象) = Arrange同じプロジェクトの先の完了記録と修正対象(遅い時刻);
        var 修正後の開始時刻 = 先の終了時刻.AddMinutes(-15);

        var 時刻を修正する = () => tested.CorrectTimes(修正対象.Id, 修正後の開始時刻, 遅い時刻);

        時刻を修正する.Should().ThrowExactly<TimeRecordOverlapException>();
        更新後の記録.Should().BeEmpty();
    }

    /// <summary>進行中記録の開始時刻を同じプロジェクトの先の完了記録に重なるよう修正すると、重複を通知し保存しないことを確かめます。</summary>
    [Fact]
    public void 進行中記録の開始時刻を同じプロジェクトの先の完了記録と重なるよう修正すると重複を通知し保存しません()
    {
        var (先の終了時刻, 修正対象) = Arrange先の完了記録がある進行中記録(開発);
        var 修正後の開始時刻 = 先の終了時刻.AddMinutes(-15);

        var 開始時刻を修正する = () => tested.CorrectStartTime(修正対象.Id, 修正後の開始時刻);

        開始時刻を修正する.Should().ThrowExactly<TimeRecordOverlapException>();
        更新後の記録.Should().BeEmpty();
    }

    /// <summary>同じプロジェクトの先の完了記録が終わった後まで、進行中記録の開始時刻を早めて保存できることを確かめます。</summary>
    [Fact(Skip = "033-進行中記録開始時刻修正-01 同じ所属で重ならない修正の仕様を先に登録します。この一件を対象にするテスト準備で解除します。")]
    public void 進行中記録の修正後の開始時刻が同じプロジェクトの完了記録の終了より後なら修正を保存します()
    {
        var (先の終了時刻, 修正対象) = Arrange先の完了記録がある進行中記録(開発);
        var 修正後の開始時刻 = 先の終了時刻.AddMinutes(15);

        tested.CorrectStartTime(修正対象.Id, 修正後の開始時刻);

        更新後の記録.Should().Equal(new TimeRecord(修正対象.Id, 修正後の開始時刻, null, 開発));
    }

    /// <summary>異なるプロジェクトの完了記録と重なる時刻まで、進行中記録の開始時刻を早めて保存できることを確かめます。</summary>
    [Fact(Skip = "033-進行中記録開始時刻修正-02 別の所属と重なる修正の仕様を先に登録します。この一件を対象にするテスト準備で解除します。")]
    public void 進行中記録の開始時刻を異なるプロジェクトの完了記録と重なるよう修正しても修正を保存します()
    {
        var 資料作成 = new Project("資料作成", "documentation");
        var (先の終了時刻, 修正対象) = Arrange先の完了記録がある進行中記録(資料作成);
        var 修正後の開始時刻 = 先の終了時刻.AddMinutes(-15);

        tested.CorrectStartTime(修正対象.Id, 修正後の開始時刻);

        更新後の記録.Should().Equal(new TimeRecord(修正対象.Id, 修正後の開始時刻, null, 資料作成));
    }

    /// <summary>同じプロジェクトの進行中記録と修正後の完了記録が重なる場合、重複を通知し保存しないことを確かめます。</summary>
    [Fact]
    public void 完了記録の時刻修正が同じプロジェクトの進行中記録と重なると重複を通知し保存しません()
    {
        var 進行中の開始時刻 = 早い時刻.AddHours(3);
        var 修正対象 = ArrangeFor完了記録の時刻修正が同じプロジェクトの進行中記録と重なると重複を通知し保存しません(進行中の開始時刻);
        timeProvider.SetUtcNow(進行中の開始時刻.AddHours(1));
        var 修正後の終了時刻 = 進行中の開始時刻.AddMinutes(30);

        var 時刻を修正する = () => tested.CorrectTimes(修正対象.Id, 早い時刻, 修正後の終了時刻);

        時刻を修正する.Should().ThrowExactly<TimeRecordOverlapException>();
        更新後の記録.Should().BeEmpty();
    }

    /// <summary>完了記録と同じプロジェクトの進行中記録を用意し、完了記録への更新を観測できるようにします。</summary>
    /// <param name="startedAt">進行中記録の開始時刻。</param>
    /// <returns>時刻修正の対象となる完了記録。</returns>
    TimeRecord ArrangeFor完了記録の時刻修正が同じプロジェクトの進行中記録と重なると重複を通知し保存しません(DateTimeOffset startedAt)
    {
        var 修正対象 = Arrange更新対象の記録(早い時刻, 早い時刻.AddHours(1), 開発);
        var 進行中の記録 = TimeRecord.Start(startedAt, 開発);
        Arrange保存済みの一覧([修正対象, 進行中の記録]);
        return 修正対象;
    }

    /// <summary>未所属の完了記録同士が時刻修正で一部重なる場合、重複を通知し、修正を保存しないことを確かめます。</summary>
    [Fact]
    public void 時刻修正で未所属の別の完了記録と一部重なると重複を通知し元の記録を変更しません()
    {
        var (修正対象, 次の完了記録) = Arrange修正対象と次の完了記録(null, null);
        var 修正後の終了時刻 = 次の完了記録.StartedAt.AddMinutes(15);

        var 時刻を修正する = () => tested.CorrectTimes(修正対象.Id, 早い時刻, 修正後の終了時刻);

        時刻を修正する.Should().ThrowExactly<TimeRecordOverlapException>();
        更新後の記録.Should().BeEmpty();
    }

    /// <summary>同じプロジェクトの次の完了記録が始まる前まで終了時刻を延ばせることを確かめます。</summary>
    [Fact]
    public void 修正後の終了時刻が同じプロジェクトの別の完了記録の開始より前なら修正を保存します()
    {
        var (修正対象, 次の完了記録) = Arrange修正対象と次の完了記録(開発, 開発);
        var 修正後の終了時刻 = 次の完了記録.StartedAt.AddMinutes(-15);

        tested.CorrectTimes(修正対象.Id, 早い時刻, 修正後の終了時刻);

        更新後の記録.Should().Equal(new TimeRecord(修正対象.Id, 早い時刻, 修正後の終了時刻, 開発));
    }

    /// <summary>同じプロジェクトの次の完了記録の開始時刻まで終了時刻を延ばし、識別子・所属・開始時刻を保って保存できることを確かめます。</summary>
    [Fact]
    public void 修正後の終了時刻が同じプロジェクトの次の完了記録の開始と同じなら修正を保存します()
    {
        var (修正対象, 次の完了記録) = Arrange修正対象と次の完了記録(開発, 開発);

        tested.CorrectTimes(修正対象.Id, 修正対象.StartedAt, 次の完了記録.StartedAt);

        更新後の記録.Should().Equal(new TimeRecord(修正対象.Id, 修正対象.StartedAt, 次の完了記録.StartedAt, 開発));
    }

    /// <summary>同じプロジェクトの前の完了記録が終わった後まで開始時刻を早められることを確かめます。</summary>
    [Fact]
    public void 修正後の開始時刻が同じプロジェクトの別の完了記録の終了より後なら修正を保存します()
    {
        var (_, 修正対象) = Arrange同じプロジェクトの先の完了記録と修正対象(遅い時刻);
        var 修正後の開始時刻 = 中間の時刻.AddMinutes(-15);

        tested.CorrectTimes(修正対象.Id, 修正後の開始時刻, 遅い時刻);

        更新後の記録.Should().Equal(new TimeRecord(修正対象.Id, 修正後の開始時刻, 遅い時刻, 開発));
    }

    /// <summary>同じプロジェクトの先の完了記録の終了時刻まで開始時刻を早め、識別子・所属・終了時刻を保って保存できることを確かめます。</summary>
    [Fact]
    public void 修正後の開始時刻が同じプロジェクトの先の完了記録の終了と同じなら修正を保存します()
    {
        var (先の終了時刻, 修正対象) = Arrange同じプロジェクトの先の完了記録と修正対象(遅い時刻);

        tested.CorrectTimes(修正対象.Id, 先の終了時刻, 遅い時刻);

        更新後の記録.Should().Equal(new TimeRecord(修正対象.Id, 先の終了時刻, 遅い時刻, 開発));
    }

    /// <summary>異なるプロジェクトの完了記録と一部重なっても、元の所属で修正を保存できることを確かめます。</summary>
    [Fact]
    public void 修正後の期間が異なるプロジェクトの完了記録と一部重なっても修正を保存します()
    {
        var 資料作成 = new Project("資料作成", "documentation");
        var (修正対象, 次の完了記録) = Arrange修正対象と次の完了記録(開発, 資料作成);
        var 修正後の終了時刻 = 次の完了記録.StartedAt.AddMinutes(15);

        tested.CorrectTimes(修正対象.Id, 早い時刻, 修正後の終了時刻);

        更新後の記録.Should().Equal(new TimeRecord(修正対象.Id, 早い時刻, 修正後の終了時刻, 開発));
    }

    /// <summary>保存先の一覧が空なら、取得結果も空になることを確かめます。</summary>
    [Fact]
    public void 保存した記録がなければ記録一覧は空です()
    {
        tested.GetRecords().Should().BeEmpty();
    }

    /// <summary>未終了と終了済みの記録を混在させ、識別子と各時刻が保存順で返ることを確かめます。</summary>
    [Fact]
    public void 記録一覧では記録中と終了済みの各記録の識別子と時刻を保存順に取得できます()
    {
        var 終了時刻 = 中間の時刻.AddHours(1);
        Arrange保存済みの一覧([次の記録.End(終了時刻), 最初の記録]);

        tested.GetRecords().Should().Equal(
            new GetTimeRecordResult(次の記録.Id, 中間の時刻, 終了時刻),
            new GetTimeRecordResult(最初の記録.Id, 早い時刻, null));
    }

    /// <summary>プロジェクトに属する保存済み記録の一覧結果にも、識別子と時刻、所属プロジェクトIDが返ることを確かめます。</summary>
    [Fact]
    public void プロジェクトに属する記録の一覧結果には識別子と時刻と所属プロジェクトIDが返ります()
    {
        var 記録 =
            ArrangeForプロジェクトに属する記録の一覧結果には識別子と時刻と所属プロジェクトIDが返ります(
                早い時刻, 中間の時刻, 開発);

        tested.GetRecords().Should().Equal(new GetTimeRecordResult(記録.Id, 早い時刻, 中間の時刻, "project"));
    }

    /// <summary>指定した所属と時刻を持つ一件を一覧に用意します。</summary>
    /// <param name="startedAt">一覧に用意する作業記録の開始時刻。</param>
    /// <param name="endedAt">一覧に用意する終了済み記録の終了時刻。</param>
    /// <param name="project">記録の一覧結果に含まれる所属先。</param>
    /// <returns>一覧に設定した作業記録。</returns>
    TimeRecord ArrangeForプロジェクトに属する記録の一覧結果には識別子と時刻と所属プロジェクトIDが返ります(
        DateTimeOffset startedAt, DateTimeOffset endedAt, Project project)
    {
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt, project);
        Arrange保存済みの一覧([record]);
        return record;
    }

    /// <summary>保存先が列挙する同じ可変の記録一覧に追加があっても、Applicationの取得済み結果は取得時点の内容を保つことを確かめます。</summary>
    [Fact]
    public void 保存先の一覧が変わっても取得済みの読取結果は取得時点の記録を含みます()
    {
        var 保存済みの記録 = ArrangeFor保存先の一覧が変わっても取得済みの読取結果は取得時点の記録を含みます(最初の記録);

        var 一覧 = tested.GetRecords();
        保存済みの記録.Add(次の記録);
        var 次の一覧 = tested.GetRecords();

        一覧.Should().Equal(new GetTimeRecordResult(最初の記録.Id, 早い時刻, null));
        次の一覧.Should().Equal(
            new GetTimeRecordResult(最初の記録.Id, 早い時刻, null),
            new GetTimeRecordResult(次の記録.Id, 中間の時刻, null));
    }

    /// <summary>後から変更できる保存先の一覧に指定した記録を用意します。</summary>
    /// <param name="record">最初の一覧取得時に含める保存済み記録。</param>
    /// <returns>保存先と共有する可変の一覧。後から記録を追加し、取得済み結果の独立性を検証できます。</returns>
    List<TimeRecord> ArrangeFor保存先の一覧が変わっても取得済みの読取結果は取得時点の記録を含みます(TimeRecord record)
    {
        List<TimeRecord> records = [record];
        Arrange保存済みの一覧(records);
        return records;
    }

    /// <summary>同じプロジェクトの先の完了記録と後の修正対象を用意し、修正対象への更新を観測できるようにします。</summary>
    /// <param name="修正対象の終了時刻">後の記録の終了時刻。null なら進行中の記録を用意します。</param>
    /// <returns>先の記録の終了時刻と修正対象の記録。</returns>
    (DateTimeOffset 先の終了時刻, TimeRecord 修正対象) Arrange同じプロジェクトの先の完了記録と修正対象(DateTimeOffset? 修正対象の終了時刻) =>
        Arrange先の完了記録と修正対象(修正対象の終了時刻, 開発);

    /// <summary>先の完了記録と10時30分からの進行中記録を保存済みにし、現在時刻を11時に設定します。</summary>
    /// <param name="修正対象の所属">進行中記録の所属先。</param>
    /// <returns>先の完了記録の終了時刻と、保存先に用意した修正対象の進行中記録。</returns>
    (DateTimeOffset 先の終了時刻, TimeRecord 修正対象) Arrange先の完了記録がある進行中記録(Project 修正対象の所属)
    {
        var 記録 = Arrange先の完了記録と修正対象(null, 修正対象の所属);
        timeProvider.SetUtcNow(遅い時刻);
        return 記録;
    }

    /// <summary>開発の9時から10時までの完了記録と10時30分開始の修正対象を保存済みにし、修正内容を観測できるようにします。</summary>
    /// <param name="修正対象の終了時刻">後の記録の終了時刻。null なら進行中の記録を用意します。</param>
    /// <param name="修正対象の所属">後の記録の所属先。</param>
    /// <returns>先の完了記録の終了時刻と、保存先に用意した修正対象の記録。</returns>
    (DateTimeOffset 先の終了時刻, TimeRecord 修正対象) Arrange先の完了記録と修正対象(
        DateTimeOffset? 修正対象の終了時刻, Project 修正対象の所属)
    {
        var 先の終了時刻 = 早い時刻.AddHours(1);
        var 先の完了記録 = TimeRecord.Start(早い時刻, 開発).End(先の終了時刻);
        var 修正対象 = Arrange更新対象の記録(中間の時刻, 修正対象の終了時刻, 修正対象の所属);
        Arrange保存済みの一覧([先の完了記録, 修正対象]);
        return (先の終了時刻, 修正対象);
    }

    /// <summary>本人のプロジェクト一覧と進行中の記録を用意し、開始要求による記録の追加を観測できるようにします。</summary>
    /// <param name="記録中">保存済みの進行中記録が属するプロジェクト。</param>
    /// <param name="登録済み">本人のプロジェクト保存先に用意する登録済みのプロジェクト群。</param>
    void Arrange進行中のプロジェクト記録(Project 記録中, Project[] 登録済み)
    {
        projects.SetupGet(it => it.All).Returns(登録済み);
        Arrange保存済みの一覧([TimeRecord.Start(早い時刻, 記録中)]);
        Arrange開始要求(中間の時刻);
    }

    /// <summary>一覧の読み取りに対し、指定順の保存済み記録を返すようにします。</summary>
    /// <param name="records">保存先が指定された順で列挙する記録群。</param>
    void Arrange保存済みの一覧(IEnumerable<TimeRecord> records) =>
        repository.SetupGet(it => it.All).Returns(records);

    /// <summary>記録を追加できる保存先を用意し、最初の開始要求の時刻を合わせます。</summary>
    /// <param name="requestedAt">記録開始時にテスト時計から返す時刻。</param>
    void Arrange開始要求(DateTimeOffset requestedAt)
    {
        Arrange記録を追加できる保存先();
        timeProvider.SetUtcNow(requestedAt);
    }

    /// <summary>記録の開始要求を受け付け、追加された記録を保持する保存先を用意します。</summary>
    void Arrange記録を追加できる保存先() =>
        repository.Setup(it => it.Add(It.IsAny<TimeRecord>()))
            .Callback<TimeRecord>(追加された記録.Add);

    /// <summary>指定した状態の記録を保存済みにし、終了要求の時刻と更新後の記録を捕捉する保存先を用意します。</summary>
    /// <param name="startedAt">終了対象として用意する記録の開始時刻。</param>
    /// <param name="requestedAt">終了要求が実行される時点のテスト時計の時刻。</param>
    /// <param name="endedAt">対象記録の既存の終了時刻。null なら記録中として用意します。</param>
    /// <param name="project">記録の所属先。null なら所属未指定にします。</param>
    /// <returns>終了要求の対象として保存先に用意した記録。</returns>
    TimeRecord Arrange終了対象の記録(
        DateTimeOffset startedAt, DateTimeOffset requestedAt, DateTimeOffset? endedAt = null, Project? project = null)
    {
        var record = Arrange更新対象の記録(startedAt, endedAt, project);
        timeProvider.SetUtcNow(requestedAt);
        return record;
    }

    /// <summary>指定した識別子の記録がないことを更新時に通知する保存先を用意します。</summary>
    /// <returns>保存先の更新要求で不在と判定する作業記録識別子。</returns>
    Guid Arrange保存先にない記録の識別子()
    {
        var id = Guid.NewGuid();
        repository.Setup(it => it.Update(id, It.IsAny<Func<TimeRecord, TimeRecord>>())).Throws<TimeRecordNotFoundException>();
        return id;
    }

    /// <summary>指定した所属の完了記録とその後に始まる完了記録を保存順に並べ、先の記録の更新を観測できるようにします。</summary>
    /// <param name="修正対象の所属">修正対象の所属先。null なら未所属。</param>
    /// <param name="次の記録の所属">後から始まる完了記録の所属先。null なら未所属。</param>
    /// <returns>時刻を修正する記録と、修正後の終了時刻を決める基準になる次の完了記録。</returns>
    (TimeRecord 修正対象, TimeRecord 次の完了記録) Arrange修正対象と次の完了記録(Project? 修正対象の所属, Project? 次の記録の所属)
    {
        var 修正対象 = Arrange更新対象の記録(早い時刻, 早い時刻.AddHours(1), 修正対象の所属);
        var 次の記録 = 次の記録の所属 is null
            ? TimeRecord.Start(中間の時刻)
            : TimeRecord.Start(中間の時刻, 次の記録の所属);
        var 次の完了記録 = 次の記録.End(遅い時刻);
        Arrange保存済みの一覧([修正対象, 次の完了記録]);
        return (修正対象, 次の完了記録);
    }

    /// <summary>指定した記録を保存済みとして用意し、更新内容を観測できるようにします。</summary>
    /// <param name="startedAt">保存済み記録の開始時刻。</param>
    /// <param name="endedAt">保存済み記録の終了時刻。記録中の場合は null。</param>
    /// <param name="project">保存済み記録の所属先。</param>
    /// <returns>保存済みの記録。</returns>
    TimeRecord Arrange保存済みの更新対象の記録(DateTimeOffset startedAt, DateTimeOffset? endedAt, Project? project)
    {
        var 記録 = Arrange更新対象の記録(startedAt, endedAt, project);
        Arrange保存済みの一覧([記録]);
        return 記録;
    }

    /// <summary>指定した記録に対する更新を受け付け、保存する内容を観測できるようにします。</summary>
    /// <param name="startedAt">更新前の開始時刻。</param>
    /// <param name="endedAt">更新前の終了時刻。記録中の場合はnull。</param>
    /// <param name="project">更新前の所属先。未指定の場合はnull。</param>
    /// <returns>保存先に用意した更新前の記録。</returns>
    TimeRecord Arrange更新対象の記録(DateTimeOffset startedAt, DateTimeOffset? endedAt, Project? project)
    {
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt, project);
        repository.Setup(it => it.Update(record.Id, It.IsAny<Func<TimeRecord, TimeRecord>>()))
            .Returns((Guid _, Func<TimeRecord, TimeRecord> update) =>
            {
                var updated = update(record);
                更新後の記録.Add(updated);
                return updated;
            });
        return record;
    }
}

/// <summary>作業記録操作が保存先へ依頼した更新を確認するためのテスト専用の検証です。</summary>
file static class TimeRecordRepositoryAssertions
{
    /// <summary>指定した保存先への識別子ごとの記録更新要求の回数を確認します。</summary>
    /// <param name="self">作業記録の更新要求を検証する保存先のモック。</param>
    extension(Mock<ITimeRecordRepository> self)
    {
        /// <summary>指定した記録への更新要求の回数を検証します。</summary>
        /// <param name="recordId">更新要求の対象として期待する作業記録の識別子。</param>
        /// <param name="times">指定した記録への更新要求に期待する回数。</param>
        public void ShouldHaveReceivedUpdateRequest(Guid recordId, Times times) =>
            self.Verify(it => it.Update(recordId, It.IsAny<Func<TimeRecord, TimeRecord>>()), times);
    }
}
