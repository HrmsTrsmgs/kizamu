using AwesomeAssertions;
using Bunit;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Kizamu.Frontend.Blazor.Client.Tests.TimeRecords;

using static TimeRecordGatewayMocks;

/// <summary>別のプロジェクトの記録と重なる終了済みの記録について、記録画面の一覧の行に示す時間と割合を検証します。</summary>
public sealed class ApportionedDurationDisplayTests : IDisposable
{
    /// <summary>重なる二つの記録の時刻の基準です。</summary>
    static readonly DateTimeOffset 開始時刻 = DateTimeOffset.Parse("2026-08-01T09:00:00Z");
    /// <summary>記録画面で最初に選択するプロジェクトです。</summary>
    readonly Project 開発 = new("開発", "development");
    /// <summary>開発とは異なる所属先として扱うプロジェクトです。</summary>
    readonly Project 調査 = new("調査", "research");
    /// <summary>基準の時刻から2時間の、終了済みの開発の記録です。後半の1時間が調査の記録と重なります。</summary>
    readonly TimeRecord 開発の記録;
    /// <summary>開発の記録より1時間後から2時間の、終了済みの調査の記録です。</summary>
    readonly TimeRecord 調査の記録;
    /// <summary>ケースごとにコンポーネントと依存サービスを分離する描画環境です。</summary>
    readonly BunitContext context = new();

    /// <summary>開発のプロジェクトを選び、二つの記録を取得した記録画面です。初回アクセス時に描画します。</summary>
    IRenderedComponent<TimeRecorderView> Tested => field ??= Arrange開発を選んだ記録画面の描画();

    /// <summary>選択中のプロジェクトの一覧にある唯一の行の表示を、空白を除いた文字列で取得します。</summary>
    string 一覧の行の表示 =>
        string.Concat(
            Tested.FindAll("[aria-label='作業記録一覧'] li").Single().TextContent.Where(it => !char.IsWhiteSpace(it)));

    /// <summary>別々のプロジェクトで1時間重なる2時間の記録と、表示に使う時計を用意します。</summary>
    public ApportionedDurationDisplayTests()
    {
        context.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(開始時刻));
        開発の記録 = TimeRecord.Start(開始時刻, 開発).End(開始時刻.AddHours(2));
        調査の記録 = TimeRecord.Start(開始時刻.AddHours(1), 調査).End(開始時刻.AddHours(3));
    }

    /// <summary>開発の記録の行には、重なりを均等に分けた実質時間を表示します。</summary>
    [Fact(Skip = "実質時間 3: 記録一覧への実質時間の表示です。画面表示のRedに着手するときに解除する")]
    public void 別々のプロジェクトで1時間重なる2時間の記録は開発の行に実質時間1時間30分と表示します() =>
        一覧の行の表示.Should().Contain("実質時間1時間30分");

    /// <summary>終了済みの記録の行では、作業時間の表示を実時間の表示へ置き換え、按分する前の2時間を示します。</summary>
    [Fact(Skip = "実質時間 4: 終了済みの記録の作業時間を、小さく表示する実時間へ置き換えます。実質時間の画面表示（実質時間 3）ができ、実時間への置き換えを扱うときに解除する")]
    public void 終了済みの記録の行には作業時間の代わりに実時間を表示します() =>
        一覧の行の表示.Should().Contain("実時間2時間0分").And.NotContain("作業時間");

    /// <summary>実質時間を示す行に、実質時間を実時間で割った割合も表示します。</summary>
    [Fact(Skip = "実質時間 5: 割合は実質時間÷実時間（1時間30分÷2時間=75%）です。実質時間の画面表示（実質時間 3）ができ、割合の併記を扱うときに解除する")]
    public void 終了済みの記録の行には実時間に対する実質時間の割合も表示します() =>
        一覧の行の表示.Should().Contain("75%");

    /// <summary>ケース内で描画したコンポーネントとその描画環境を解放します。</summary>
    public void Dispose() => context.Dispose();

    /// <summary>二つの記録を返すサービスにつないだ記録画面を、開発のプロジェクトを選んで描画します。</summary>
    /// <returns>開発のプロジェクトを選んで描画した記録画面。描画環境の破棄とともに解放します。</returns>
    IRenderedComponent<TimeRecorderView> Arrange開発を選んだ記録画面の描画()
    {
        var recorder = new TimeRecorderViewModel(一覧を返す記録サービスを用意する([開発の記録, 調査の記録]).Object);
        return context.Render<TimeRecorderView>(
            parameters => parameters
                .Add(it => it.ViewModel, recorder)
                .Add(it => it.SelectedProject, 開発)
                .Add(it => it.OnLoad, recorder.LoadAsync)
                .Add(it => it.OnToggleRecording, recorder.ToggleRecordingAsync));
    }
}
