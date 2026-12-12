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
    [Fact]
    public void 別々のプロジェクトで1時間重なる2時間の記録は開発の行に実質時間1時間30分と表示します() =>
        一覧の行の表示.Should().Contain("実質時間1時間30分");

    /// <summary>終了済みの記録の行では、作業時間の表示を実時間の表示へ置き換え、按分する前の2時間を示します。</summary>
    [Fact]
    public void 終了済みの記録の行には作業時間の代わりに実時間を表示します() =>
        一覧の行の表示.Should().Contain("実時間2時間0分").And.NotContain("作業時間");

    /// <summary>重なり方が途中で変わる記録の行に、並行数の逆数である割合を時間帯ごとに時間順で表示します。</summary>
    [Fact(Skip = "実質時間 17: 割合は実質時間÷実時間ではなく、均等按分の並行数の逆数（二件の並行なら50%）で、重なり方が途中で変わる記録は時間帯ごとに表示します（UTCで開発9〜11時と調査10〜12時なら、開発は最初の1時間が100%、次の1時間が50%。画面は日本時間で表示するため、時刻の表示は9時間進む）。表示の形（「100%→50%」は案）と時間帯の区切り方は未確定のため、時間順に「100%」「50%」が並ぶことだけを確認します。ViewModelの時間帯ごとの並行数の取得（実質時間 14）と、並行数から割合の文字列への整形（実質時間 13）ができ、割合の併記を扱うときに解除する")]
    public void 重なり方が途中で変わる記録の行には時間帯ごとの割合を時間順に表示します() =>
        一覧の行の表示.Should().MatchRegex("100%.*50%");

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
