using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.Projects;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Kizamu.Backend.AspNetCore.Application.Tests.TimeRecords;

/// <summary>開始・終了・所属の割り当て・一覧取得に伴う保存操作と、結果に含まれる識別子・時刻・失敗理由を検証します。</summary>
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

    /// <summary>本人の登録プロジェクトです。保存済み記録の所属先と、記録への割り当て先に使います。</summary>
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
        Arrange登録済みのプロジェクト(project);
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
        var id = Arrange保存先にない記録();

        var 終了する = () => tested.End(id);

        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    /// <summary>未指定の完了記録を登録プロジェクトへ割り当てると、保存後の一覧で識別子と時刻を保ったまま所属を取得できることを確かめます。</summary>
    [Fact]
    public void 未指定の完了記録に登録済みプロジェクトを割り当てると記録一覧では識別子と時刻を保ったまま所属が反映されます()
    {
        var 記録 = Arrange割り当て対象の記録(早い時刻, 中間の時刻, 登録済み: [開発]);

        tested.AssignProject(記録.Id, 開発.Id);

        tested.GetRecords().Should().Equal(new GetTimeRecordResult(記録.Id, 早い時刻, 中間の時刻, 開発.Id));
    }

    /// <summary>記録中の記録への割り当てを拒否し、一覧の内容が変わらないことを確かめます。</summary>
    [Fact(Skip = "記録の後分類 1: 記録中の記録への割り当てをまだ拒否していません。解除条件: この拒否を実装するサイクルで解除します。")]
    public void 記録中の記録にプロジェクトを割り当てようとするとTimeRecordNotEndedExceptionが投げられ記録一覧は変わりません()
    {
        var 記録 = Arrange割り当て対象の記録(早い時刻, endedAt: null, 登録済み: [開発]);

        var 割り当てる = () => tested.AssignProject(記録.Id, 開発.Id);

        割り当てる.Should().ThrowExactly<TimeRecordNotEndedException>();
        tested.GetRecords().Should().Equal(new GetTimeRecordResult(記録.Id, 早い時刻, null));
    }

    /// <summary>本人の登録プロジェクトにない識別子への割り当てを不在として通知し、一覧の内容が変わらないことを確かめます。</summary>
    [Fact(Skip = "記録の後分類 2: 登録されていないプロジェクトの指定をProjectNotFoundExceptionで通知していません。解除条件: この通知を実装するサイクルで解除します。")]
    public void 登録されていないプロジェクトの識別子を割り当てようとするとProjectNotFoundExceptionが投げられ記録一覧は変わりません()
    {
        var 記録 = Arrange割り当て対象の記録(早い時刻, 中間の時刻, 登録済み: [開発]);

        var 割り当てる = () => tested.AssignProject(記録.Id, "unregistered");

        割り当てる.Should().ThrowExactly<ProjectNotFoundException>();
        tested.GetRecords().Should().Equal(new GetTimeRecordResult(記録.Id, 早い時刻, 中間の時刻));
    }

    /// <summary>割り当て対象の識別子が見つからない場合、記録の不在を示す例外が呼び出し側へ届くことを確かめます。</summary>
    [Fact(Skip = "記録の後分類 3: 保存先にない記録への割り当ての扱いは後続の対象です。解除条件: この扱いを検証対象にするサイクルで解除します。")]
    public void 保存先にない記録にプロジェクトを割り当てようとするとTimeRecordNotFoundExceptionが投げられます()
    {
        var id =
            ArrangeFor保存先にない記録にプロジェクトを割り当てようとするとTimeRecordNotFoundExceptionが投げられます(開発);

        var 割り当てる = () => tested.AssignProject(id, 開発.Id);

        割り当てる.Should().ThrowExactly<TimeRecordNotFoundException>();
    }

    /// <summary>本人の登録プロジェクトがあり、割り当て対象の記録は存在しない状態を用意します。</summary>
    /// <param name="project">本人の登録済みプロジェクト。</param>
    /// <returns>保存先の更新要求で不在と判定する作業記録識別子。</returns>
    Guid ArrangeFor保存先にない記録にプロジェクトを割り当てようとするとTimeRecordNotFoundExceptionが投げられます(Project project)
    {
        Arrange登録済みのプロジェクト(project);
        return Arrange保存先にない記録();
    }

    /// <summary>所属済みの完了記録を別の登録プロジェクトへ割り当てると、識別子と時刻を保って所属が変わることを確かめます。</summary>
    [Fact(Skip = "記録の後分類 4: 所属の変更は後続の対象です。解除条件: 所属の変更を扱うサイクルで解除します。")]
    public void 所属済みの完了記録に別の登録プロジェクトを割り当てると記録一覧では識別子と時刻を保ったまま所属が変わります()
    {
        var 資料作成 = new Project("資料作成", "documentation");
        var 記録 = Arrange割り当て対象の記録(早い時刻, 中間の時刻, 登録済み: [開発, 資料作成], 所属先: 開発);

        tested.AssignProject(記録.Id, 資料作成.Id);

        tested.GetRecords().Should().Equal(new GetTimeRecordResult(記録.Id, 早い時刻, 中間の時刻, 資料作成.Id));
    }

    /// <summary>所属済みの完了記録の所属を解除すると、識別子と時刻を保って未指定になることを確かめます。</summary>
    [Fact(Skip = "記録の後分類 5: 所属の解除は未実装です。解除条件: 所属の解除を扱うサイクルで解除します。")]
    public void 所属済みの完了記録の所属を解除すると記録一覧では識別子と時刻を保ったまま所属がなくなります()
    {
        var 記録 = Arrange割り当て対象の記録(早い時刻, 中間の時刻, 登録済み: [開発], 所属先: 開発);

        tested.AssignProject(記録.Id, null);

        tested.GetRecords().Should().Equal(new GetTimeRecordResult(記録.Id, 早い時刻, 中間の時刻));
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

    /// <summary>本人のプロジェクト一覧と進行中の記録を用意し、開始要求による記録の追加を観測できるようにします。</summary>
    /// <param name="記録中">保存済みの進行中記録が属するプロジェクト。</param>
    /// <param name="登録済み">本人のプロジェクト保存先に用意する登録済みのプロジェクト群。</param>
    void Arrange進行中のプロジェクト記録(Project 記録中, Project[] 登録済み)
    {
        Arrange登録済みのプロジェクト(登録済み);
        Arrange保存済みの一覧([TimeRecord.Start(早い時刻, 記録中)]);
        Arrange開始要求(中間の時刻);
    }

    /// <summary>本人のプロジェクト保存先に、指定したプロジェクトが登録されている状態を用意します。</summary>
    /// <param name="登録済み">本人の登録済みプロジェクト群。保存先はこの順で列挙します。</param>
    void Arrange登録済みのプロジェクト(params Project[] 登録済み) =>
        projects.SetupGet(it => it.All).Returns(登録済み);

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
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt, project);
        repository.Setup(it => it.Update(record.Id, It.IsAny<Func<TimeRecord, TimeRecord>>()))
            .Returns((Guid _, Func<TimeRecord, TimeRecord> update) =>
            {
                var updated = update(record);
                更新後の記録.Add(updated);
                return updated;
            });
        timeProvider.SetUtcNow(requestedAt);
        return record;
    }

    /// <summary>登録済みプロジェクトと保存済み記録一件を用意し、記録の更新が以後の一覧に反映される保存先にします。</summary>
    /// <param name="startedAt">一覧に用意する記録の開始時刻。</param>
    /// <param name="endedAt">一覧に用意する記録の終了時刻。null なら記録中として用意します。</param>
    /// <param name="登録済み">本人の登録済みプロジェクト群。</param>
    /// <param name="所属先">記録の現在の所属先。null なら所属未指定にします。</param>
    /// <returns>割り当て対象として保存先に用意した記録。</returns>
    TimeRecord Arrange割り当て対象の記録(
        DateTimeOffset startedAt, DateTimeOffset? endedAt, Project[] 登録済み, Project? 所属先 = null)
    {
        var record = new TimeRecord(Guid.NewGuid(), startedAt, endedAt, 所属先);
        List<TimeRecord> records = [record];
        Arrange登録済みのプロジェクト(登録済み);
        Arrange保存済みの一覧(records);
        repository.Setup(it => it.Update(record.Id, It.IsAny<Func<TimeRecord, TimeRecord>>()))
            .Returns((Guid _, Func<TimeRecord, TimeRecord> update) => records[0] = update(records[0]));
        return record;
    }

    /// <summary>指定した記録が存在せず、更新要求が記録の不在として扱われる保存先を用意します。</summary>
    /// <returns>保存先の更新要求で不在と判定する作業記録識別子。</returns>
    Guid Arrange保存先にない記録()
    {
        var id = Guid.NewGuid();
        repository.Setup(it => it.Update(id, It.IsAny<Func<TimeRecord, TimeRecord>>())).Throws<TimeRecordNotFoundException>();
        return id;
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
