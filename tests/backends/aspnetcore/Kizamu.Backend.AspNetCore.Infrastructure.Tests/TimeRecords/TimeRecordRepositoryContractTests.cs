using System.Collections.Concurrent;
using AwesomeAssertions;
using Kizamu.Backend.AspNetCore.Application.TimeRecords;
using Kizamu.Domain;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Tests.TimeRecords;

/// <summary>保存方式に共通する、追加順の一覧、更新の結果と失敗時の保存状態を検証します。</summary>
/// <param name="createRepository">各テスト専用の空の保存先を作る関数。</param>
public abstract class TimeRecordRepositoryContractTests(Func<ITimeRecordRepository> createRepository) : IDisposable
{
    /// <summary>最初の記録の開始と終了時刻の算出に使う UTC 時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>開始時刻順と追加順を区別するための、より遅い UTC 時刻です。</summary>
    static readonly DateTimeOffset 次の開始時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);
    /// <summary>各ケースが必要に応じて保存先に加える未終了の記録です。</summary>
    readonly TimeRecord 最初の記録 = TimeRecord.Start(開始時刻);
    /// <summary>開始時刻の順序や別の識別子を検証するときに使う二件目の記録です。</summary>
    readonly TimeRecord 次の記録 = TimeRecord.Start(次の開始時刻);

    /// <summary>このケースの開始時に新しく用意した検証対象の保存先です。</summary>
    protected ITimeRecordRepository Tested { get; } = createRepository();

    /// <summary>まだ何も追加していない保存先から、空の一覧を取得できることを確かめます。</summary>
    [Fact]
    public void 作業記録を追加していない場合は空の一覧を取得できます()
    {
        Tested.All.Should().BeEmpty();
    }

    /// <summary>一件の追加後に、その識別子と内容を持つ記録だけが一覧に返ることを確かめます。</summary>
    [Fact]
    public void 作業記録を一件追加すると一覧にはその記録だけが含まれます()
    {
        Tested.Add(最初の記録);

        Tested.All.Should().Equal([最初の記録]);
    }

    /// <summary>開始時刻と逆順に追加しても、一覧には追加順で二件が並ぶことを確かめます。</summary>
    [Fact]
    public void 作業記録を二件追加すると一覧には両方の記録が追加順に並びます()
    {
        Tested.Add(次の記録);
        Tested.Add(最初の記録);

        Tested.All.Should().Equal([次の記録, 最初の記録]);
    }

    /// <summary>保存済みの記録を終了する更新を適用すると、戻り値と取得し直した記録に同じ終了時刻が含まれることを確かめます。</summary>
    [Fact]
    public void 保存した作業記録を終了すると更新結果と再取得した記録に終了時刻が反映されます()
    {
        Arrange保存済みの記録(最初の記録);
        var 終了時刻 = 最初の記録.StartedAt.AddMinutes(90);
        var 終了した記録 = new TimeRecord(最初の記録.Id, 最初の記録.StartedAt, 終了時刻);

        Tested.Update(最初の記録.Id, it => it.End(終了時刻)).Should().Be(終了した記録);
        Tested.All.Should().Equal([終了した記録]);
    }

    /// <summary>先に追加した記録を終了しても一覧内の位置が変わらず、終了時刻が反映されることを確かめます。</summary>
    [Fact]
    public void 作業記録を終了済みに更新すると一覧での位置は変わらず終了時刻が反映されます()
    {
        Arrange保存済みの記録(最初の記録, 次の記録);
        var 終了した記録 = 最初の記録.End(次の開始時刻);

        Tested.Update(最初の記録.Id, it => it.End(次の開始時刻)).Should().Be(終了した記録);
        Tested.All.Should().Equal([終了した記録, 次の記録]);
    }

    /// <summary>空の保存先で更新を要求すると記録の不在を示す例外が発生し、一覧も空のままであることを確かめます。</summary>
    [Fact]
    public void 空の保存先で記録を更新するとTimeRecordNotFoundExceptionが投げられます()
    {
        var 更新する = () => Tested.Update(最初の記録.Id, it => it.End(最初の記録.StartedAt.AddMinutes(90)));

        更新する.Should().ThrowExactly<TimeRecordNotFoundException>();
        Tested.All.Should().BeEmpty();
    }

    /// <summary>他の記録がある保存先でも、未保存の識別子への更新は失敗し、既存記録が変わらないことを確かめます。</summary>
    [Fact]
    public void 未保存の記録を更新するとTimeRecordNotFoundExceptionが投げられ保存済みの記録は変わりません()
    {
        Arrange保存済みの記録(最初の記録);

        var 終了する = () => Tested.Update(次の記録.Id, it => it.End(次の記録.StartedAt));
        終了する.Should().ThrowExactly<TimeRecordNotFoundException>();

        Tested.All.Should().Equal([最初の記録]);
    }

    /// <summary>終了済み記録に再度終了を適用して失敗しても、保存内容と一覧の順序が保たれることを確かめます。</summary>
    [Fact]
    public void 更新処理が失敗しても保存済みの記録と一覧の順序は変わりません()
    {
        var 終了済みの記録 = 最初の記録.End(次の開始時刻);
        Arrange保存済みの記録(終了済みの記録, 次の記録);

        var 更新する =
            () => Tested.Update(
                終了済みの記録.Id, it => it.End(次の開始時刻.AddMinutes(30)));

        更新する.Should().ThrowExactly<Kizamu.Domain.TimeRecordAlreadyEndedException>();
        Tested.All.Should().Equal(終了済みの記録, 次の記録);
    }

    /// <summary>同じ記録の終了が競合しても片方だけが成功し、その更新結果が唯一の保存内容となることを確かめます。</summary>
    [Fact]
    public void 同じ記録へ並行して終了の更新を適用すると一方だけが成功しその更新結果が保存されます()
    {
        Arrange保存済みの記録(最初の記録);

        var (results, errors) = 並行して終了する(最初の記録.Id, 次の開始時刻, 次の開始時刻.AddMinutes(30));

        var 終了した記録 = results.Should().ContainSingle().Which;
        errors.Should().ContainSingle().Which.Should().BeOfType<Kizamu.Domain.TimeRecordAlreadyEndedException>();
        Tested.All.Should().Equal(終了した記録);
    }

    /// <summary>同じ記録への二つの終了更新を並行して実行し、成功と例外を収集します。</summary>
    /// <param name="recordId">二つの終了要求が共通して指定する保存済み記録の識別子。</param>
    /// <param name="firstEndedAt">一方の終了更新で指定する終了時刻。</param>
    /// <param name="secondEndedAt">他方の終了更新で指定する終了時刻。</param>
    /// <returns>成功した更新の戻り値と失敗した更新の例外の組。並行実行のため各集合の順序は保証しません。</returns>
    (IReadOnlyCollection<TimeRecord> Results, IReadOnlyCollection<Exception> Errors) 並行して終了する(
        Guid recordId, DateTimeOffset firstEndedAt, DateTimeOffset secondEndedAt)
    {
        var results = new ConcurrentBag<TimeRecord>();
        var errors = new ConcurrentBag<Exception>();
        Parallel.ForEach(
            [firstEndedAt, secondEndedAt],
            endedAt =>
            {
                var error = Record.Exception(() => results.Add(Tested.Update(recordId, it => it.End(endedAt))));
                if (error is not null)
                    errors.Add(error);
            });
        return (results, errors);
    }

    /// <summary>各テストで用意した保存先が破棄を必要とする場合に解放します。</summary>
    public void Dispose()
    {
        (Tested as IDisposable)?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>指定された記録を、並び順を保って更新前の保存先へ用意します。</summary>
    /// <param name="records">更新前の保存状態として配列の順に追加する記録群。</param>
    void Arrange保存済みの記録(params TimeRecord[] records)
    {
        foreach (var record in records)
            Tested.Add(record);
    }
}
