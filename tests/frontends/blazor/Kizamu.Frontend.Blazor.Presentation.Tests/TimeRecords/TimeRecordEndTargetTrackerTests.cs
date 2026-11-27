using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Presentation.Tests.TimeRecords;

public sealed class TimeRecordEndTargetTrackerTests
{
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.UnixEpoch;
    readonly TimeRecord 先に開始した記録 = TimeRecord.Start(開始時刻);
    readonly TimeRecord 次に開始した記録 = TimeRecord.Start(開始時刻.AddMinutes(1));
    readonly Project プロジェクトA = new("プロジェクトA");
    readonly TimeRecordEndTargetTracker tested = new();

    [Fact]
    public void 終了対象を割り当てていないプロジェクトには終了対象がありません()
    {
        tested.FindEndTarget(プロジェクトA, [先に開始した記録]).Should().BeNull();
    }

    [Fact]
    public void 終了対象には現在の一覧にある同じ識別子の最新の記録を返します()
    {
        tested.Assign(null, 先に開始した記録);
        var 再取得した記録 = new TimeRecord(先に開始した記録.Id, 開始時刻.AddMinutes(1), null);

        tested.FindEndTarget(null, [次に開始した記録, 再取得した記録]).Should().Be(再取得した記録);
    }

    [Fact]
    public void 割り当てた記録が現在の一覧にないときは終了対象を返しません()
    {
        tested.Assign(null, 先に開始した記録);

        tested.FindEndTarget(null, [次に開始した記録]).Should().BeNull();
    }

    [Fact]
    public void 同じ名前の別のプロジェクトには終了対象を割り当てません()
    {
        tested.Assign(プロジェクトA, 先に開始した記録);
        var 同名の別プロジェクト = new Project(プロジェクトA.Name);

        tested.FindEndTarget(同名の別プロジェクト, [先に開始した記録]).Should().BeNull();
    }

    [Fact]
    public void プロジェクトの終了対象を解除しても未指定の終了対象は残ります()
    {
        tested.Assign(null, 先に開始した記録);
        tested.Assign(プロジェクトA, 次に開始した記録);
        TimeRecord[] 一覧 = [先に開始した記録, 次に開始した記録];

        tested.Unassign(プロジェクトA);

        tested.FindEndTarget(プロジェクトA, 一覧).Should().BeNull();
        tested.FindEndTarget(null, 一覧).Should().Be(先に開始した記録);
    }

    [Fact]
    public void 一覧の取得中に開始した記録は応答の先頭に別の未終了記録があっても終了対象になります()
    {
        tested.Assign(null, 先に開始した記録);
        TimeRecord[] 一覧 = [次に開始した記録, 先に開始した記録];

        tested.Reconcile(null, 一覧, [先に開始した記録]);

        tested.FindEndTarget(null, 一覧).Should().Be(先に開始した記録);
    }

    [Fact]
    public void 一覧の最初の割り当て可能な未終了記録を選択中のプロジェクトの終了対象にします()
    {
        tested.Assign(プロジェクトA, 先に開始した記録);
        var 終了済み記録 = TimeRecord.Start(開始時刻).End(開始時刻.AddMinutes(1));
        var 後の記録 = TimeRecord.Start(開始時刻.AddMinutes(2));
        TimeRecord[] 一覧 = [終了済み記録, 先に開始した記録, 次に開始した記録, 後の記録];

        tested.Reconcile(null, 一覧, []);

        tested.FindEndTarget(null, 一覧).Should().Be(次に開始した記録);
    }

    [Fact]
    public void 既に選択中のプロジェクトに割り当てた記録も更新後の一覧の終了対象になります()
    {
        tested.Assign(プロジェクトA, 先に開始した記録);
        TimeRecord[] 一覧 = [先に開始した記録, 次に開始した記録];

        tested.Reconcile(プロジェクトA, 一覧, []);

        tested.FindEndTarget(プロジェクトA, 一覧).Should().Be(先に開始した記録);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 一覧で未終了と確認できなくなった記録は次の取得で再び未終了になっても以前の割り当てに戻りません(bool 終了済み記録が一覧にある)
    {
        tested.Assign(null, 先に開始した記録);
        tested.Assign(プロジェクトA, 次に開始した記録);
        TimeRecord[] 確認後の一覧 =
            終了済み記録が一覧にある
                ? [先に開始した記録.End(開始時刻.AddHours(1)), 次に開始した記録]
                : [次に開始した記録];
        tested.Reconcile(プロジェクトA, 確認後の一覧, []);
        TimeRecord[] 再取得した一覧 = [次に開始した記録, 先に開始した記録];

        tested.Reconcile(プロジェクトA, 再取得した一覧, []);

        tested.FindEndTarget(null, 再取得した一覧).Should().BeNull();
        tested.FindEndTarget(プロジェクトA, 再取得した一覧).Should().Be(次に開始した記録);
    }

    [Fact]
    public void 選択中のプロジェクトへ割り当て可能な未終了記録がなければ終了対象を解除します()
    {
        tested.Assign(null, 先に開始した記録);
        tested.Assign(プロジェクトA, 次に開始した記録);
        TimeRecord[] 一覧 = [先に開始した記録.End(開始時刻.AddHours(1)), 次に開始した記録];

        tested.Reconcile(null, 一覧, []);

        tested.FindEndTarget(null, 一覧).Should().BeNull();
        tested.FindEndTarget(プロジェクトA, 一覧).Should().Be(次に開始した記録);
    }
}
