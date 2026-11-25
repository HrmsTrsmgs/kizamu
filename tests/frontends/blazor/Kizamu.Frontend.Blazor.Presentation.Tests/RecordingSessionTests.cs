using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Kizamu.Frontend.Blazor.TestSupport;

namespace Kizamu.Frontend.Blazor.Presentation.Tests;

public sealed class RecordingSessionTests
{
    readonly RecordingSession tested = new();
    readonly TimeRecord 記録 = TimeRecord.Start(DateTimeOffset.UnixEpoch);

    [Fact]
    public void ログイン中に初期表示の指定が変わっても認証した記録画面を保持します()
    {
        tested.SignIn(new StubTimeRecordService(記録, 記録));
        var ログインした記録画面 = tested.Recorder;
        ログインした記録画面.Should().NotBeNull();

        tested.SetInitialRecorder(null);

        tested.Recorder.Should().BeSameAs(ログインした記録画面);
    }

    [Fact]
    public void ログアウトすると初期表示を再指定しても記録画面は閉じたままで登録済みのプロジェクトも消えます()
    {
        var 初期の記録画面 = new TimeRecorderViewModel(new StubTimeRecordService(記録, 記録));
        tested.SetInitialRecorder(初期の記録画面);
        tested.ProjectTabs.Registration.ProjectName = "プロジェクトA";
        tested.ProjectTabs.Registration.Register();

        tested.SignOut();
        tested.SetInitialRecorder(初期の記録画面);

        tested.Recorder.Should().BeNull();
        tested.ProjectTabs.Projects.Should().BeEmpty();
    }
}
