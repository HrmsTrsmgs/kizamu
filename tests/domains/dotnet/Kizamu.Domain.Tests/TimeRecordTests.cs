using AwesomeAssertions;
using Kizamu.Domain;

namespace Kizamu.Domain.Tests;

/// <summary>記録の復元、等価性、開始・終了の状態遷移、所属の変更、時刻の修正と経過時間の計算を検証します。</summary>
public sealed class TimeRecordTests
{
    /// <summary>開始時と終了時の応答が同じ作業を指すか比較するための固定識別子です。</summary>
    static readonly Guid 記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000001");
    /// <summary>記録の開始、時刻表示、経過時間の期待値をそろえる固定の基準時刻です。</summary>
    static readonly DateTimeOffset 開始時刻 = new(2026, 8, 1, 9, 0, 0, TimeSpan.Zero);
    /// <summary>記録の終了結果や経過時間の期待値に使う固定の時刻です。</summary>
    static readonly DateTimeOffset 終了時刻 = new(2026, 8, 1, 10, 30, 0, TimeSpan.Zero);

    /// <summary>固定の時刻に開始し、終了や経過時間の取得に使う進行中の記録です。</summary>
    readonly TimeRecord tested = TimeRecord.Start(開始時刻);

    /// <summary>所属先を指定して復元した進行中の記録の所属と、終了や開始時刻の修正を検証します。</summary>
    public sealed class WithProjectTests
    {
        /// <summary>復元前後と終了後の所属を同じインスタンスで検証するプロジェクトです。</summary>
        readonly Project 開発 = new("開発");
        /// <summary>開発に属する作業記録を復元し、所属の保持を検証する対象です。</summary>
        readonly TimeRecord tested;

        /// <summary>指定したプロジェクトに属する未終了の記録をケースごとに復元します。</summary>
        public WithProjectTests() => tested = new(記録ID, 開始時刻, null, 開発);

        /// <summary>プロジェクト付きの記録を復元すると指定された所属を取得できます。</summary>
        [Fact]
        public void プロジェクト付きの記録を復元すると指定された所属を取得できます()
        {
            tested.Project.Should().Be(開発);
        }

        /// <summary>プロジェクトの記録を終了しても所属は変わりません。</summary>
        [Fact]
        public void プロジェクトの記録を終了しても所属は変わりません()
        {
            tested.End(終了時刻).Project.Should().Be(開発);
        }
        /// <summary>進行中の記録の開始時刻を修正しても識別子と所属、記録中の状態と元の記録が保たれることを検証します。</summary>
        [Fact]
        public void 進行中の記録の開始時刻を修正すると同じ識別子と所属で記録中のまま元の記録は変わりません()
        {
            var 修正後の開始時刻 = 開始時刻.AddMinutes(-15);

            var 修正した記録 = tested.CorrectStartTime(修正後の開始時刻);

            修正した記録.Should().Be(new TimeRecord(記録ID, 修正後の開始時刻, null, 開発));
            修正した記録.IsRecording.Should().BeTrue();
            tested.Should().Be(new TimeRecord(記録ID, 開始時刻, null, 開発));
            tested.IsRecording.Should().BeTrue();
        }
    }

    /// <summary>所属未指定の完了記録の分類、等価性、経過時間と再終了時の振る舞いを検証します。</summary>
    public sealed class CompletedRecordWithoutProjectTests
    {
        /// <summary>固定の識別子と時刻を持つ所属未指定の完了記録です。</summary>
        readonly TimeRecord tested = new(記録ID, 開始時刻, 終了時刻);
        /// <summary>完了記録を分類する際の通常のプロジェクトです。</summary>
        readonly Project 開発 = new("開発");

        /// <summary>未指定の完了記録に所属を割り当てても識別子と時刻を保つことを検証します。</summary>
        [Fact]
        public void 未指定の完了記録を分類すると同じ識別子と時刻で所属を取得できます()
        {
            tested.AssignProject(開発).Should().Be(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発));
        }

        /// <summary>プロジェクト未指定の記録を同じ識別子・開始時刻・終了時刻で復元したとき、二つの記録が値として等しいことを確かめます。</summary>
        [Fact]
        public void プロジェクト未指定で識別子と開始時刻と終了時刻が同じ記録は等しくなります()
        {
            var 復元した記録 = new TimeRecord(記録ID, 開始時刻, 終了時刻);

            (tested == 復元した記録).Should().BeTrue();
        }

        /// <summary>両方ともプロジェクト未指定で識別子だけが異なる記録は等しくなりません。</summary>
        [Fact]
        public void 両方ともプロジェクト未指定で識別子だけが異なる記録は等しくなりません()
        {
            var 別の記録ID = Guid.Parse("019cde5b-4c00-7000-8000-000000000002");
            var 比較する記録 = new TimeRecord(別の記録ID, 開始時刻, 終了時刻);

            (tested == 比較する記録).Should().BeFalse();
        }

        /// <summary>両方ともプロジェクト未指定で開始時刻だけが異なる記録は等しくなりません。</summary>
        [Fact]
        public void 両方ともプロジェクト未指定で開始時刻だけが異なる記録は等しくなりません()
        {
            var 比較する記録 = new TimeRecord(記録ID, 開始時刻.AddMinutes(1), 終了時刻);

            (tested == 比較する記録).Should().BeFalse();
        }

        /// <summary>両方ともプロジェクト未指定で終了時刻だけが異なる記録は等しくなりません。</summary>
        [Fact]
        public void 両方ともプロジェクト未指定で終了時刻だけが異なる記録は等しくなりません()
        {
            var 比較する記録 = new TimeRecord(記録ID, 開始時刻, 終了時刻.AddMinutes(1));

            (tested == 比較する記録).Should().BeFalse();
        }

        /// <summary>終了済みの記録の経過時間は指定した時刻にかかわらず開始から終了までです。</summary>
        [Fact]
        public void 終了済みの記録の経過時間は指定した時刻にかかわらず開始から終了までです()
        {
            tested.DurationAt(終了時刻.AddDays(1)).Should().Be(TimeSpan.FromMinutes(90));
        }

        /// <summary>終了済みの記録を再び終了すると例外が投げられ元の終了時刻は保たれます。</summary>
        /// <param name="終了後の分数">既存の終了時刻から再終了を要求する時刻までの分数。0 なら同時刻で再終了します。</param>
        [Theory]
        [InlineData(0)]
        [InlineData(30)]
        public void 終了済みの記録を再び終了すると例外が投げられ元の終了時刻は保たれます(int 終了後の分数)
        {
            var 終了する = () => tested.End(終了時刻.AddMinutes(終了後の分数));

            終了する.Should().ThrowExactly<TimeRecordAlreadyEndedException>();
            tested.EndedAt.Should().Be(終了時刻);
        }
    }

    /// <summary>所属を持つ完了記録の割り当て先の変更と解除、時刻の修正を検証します。</summary>
    public sealed class CompletedRecordWithProjectTests
    {
        /// <summary>変更前の完了記録の所属先です。</summary>
        readonly Project 開発 = new("開発");
        /// <summary>所属や時刻を変更する前の完了記録です。</summary>
        readonly TimeRecord tested;
        /// <summary>所属の変更先となる通常のプロジェクトです。</summary>
        readonly Project 調査 = new("調査");

        /// <summary>開発に属する完了記録をケースごとに復元します。</summary>
        public CompletedRecordWithProjectTests() => tested = new(記録ID, 開始時刻, 終了時刻, 開発);

        /// <summary>完了記録の所属を変更しても識別子と時刻を保つことを検証します。</summary>
        [Fact]
        public void 完了記録の割り当て先を変えると同じ識別子と時刻で新しいプロジェクトに属します()
        {
            tested.AssignProject(調査).Should().Be(new TimeRecord(記録ID, 開始時刻, 終了時刻, 調査));
        }

        /// <summary>完了記録の所属を解除しても識別子と時刻を保つことを検証します。</summary>
        [Fact]
        public void 完了記録の割り当てを解除すると識別子と時刻を保った未指定の記録になります()
        {
            tested.AssignProject(null).Should().Be(new TimeRecord(記録ID, 開始時刻, 終了時刻));
        }

        /// <summary>完了記録の開始時刻だけの修正は拒否され、元の識別子、時刻と所属が保たれることを検証します。</summary>
        [Fact]
        public void 完了記録の開始時刻だけを修正すると例外が発生し元の記録は変わりません()
        {
            var 開始時刻を修正する = () => tested.CorrectStartTime(開始時刻.AddMinutes(-15));

            開始時刻を修正する.Should().ThrowExactly<TimeRecordAlreadyEndedException>();
            tested.Should().Be(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発));
        }

        /// <summary>完了記録の開始・終了時刻の修正が、識別子と所属を保った別の記録を返すことを検証します。</summary>
        [Fact]
        public void 完了記録の時刻を修正すると同じ識別子と所属で指定した時刻の記録が返り元の記録は変わりません()
        {
            var 修正後の開始時刻 = 開始時刻.AddMinutes(-15);
            var 修正後の終了時刻 = 終了時刻.AddMinutes(20);

            var 修正した記録 = tested.CorrectTimes(修正後の開始時刻, 修正後の終了時刻);

            修正した記録.Should().Be(new TimeRecord(記録ID, 修正後の開始時刻, 修正後の終了時刻, 開発));
            tested.Should().Be(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発));
        }

        /// <summary>完了記録の修正後の開始・終了時刻が同じ場合に例外が発生し、元の記録が保たれることを検証します。</summary>
        [Fact]
        public void 完了記録の修正後の開始時刻と終了時刻が同じ場合は例外が発生し元の記録は変わりません()
        {
            var 時刻を修正する = () => tested.CorrectTimes(開始時刻, 開始時刻);

            時刻を修正する.Should().ThrowExactly<ArgumentException>();
            tested.Should().Be(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発));
        }

        /// <summary>完了記録の修正後の終了時刻が開始時刻より前なら例外が発生し、元の記録が保たれることを検証します。</summary>
        [Fact]
        public void 完了記録の修正後の終了時刻が開始時刻より前の場合は例外が発生し元の記録は変わりません()
        {
            var 時刻を修正する = () => tested.CorrectTimes(開始時刻, 開始時刻.AddMinutes(-1));

            時刻を修正する.Should().ThrowExactly<ArgumentException>();
            tested.Should().Be(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発));
        }
    }

    /// <summary>プロジェクトを指定して開始した記録の開始時刻、所属、記録中の状態と識別子を検証します。</summary>
    public sealed class StartedRecordWithProjectTests
    {
        /// <summary>記録の開始時に指定し、所属の期待値にも使うプロジェクトです。</summary>
        readonly Project 開発 = new("開発");
        /// <summary>開発を指定して固定の時刻に開始した記録です。</summary>
        readonly TimeRecord tested;

        /// <summary>指定したプロジェクトの記録をケースごとに開始します。</summary>
        public StartedRecordWithProjectTests() => tested = TimeRecord.Start(開始時刻, 開発);

        /// <summary>プロジェクトを指定して記録を開始すると指定した時刻が開始時刻になります。</summary>
        [Fact(Skip = "01-記録開始-01 プロジェクトを指定する開始の開始時刻を検証する直接テストを登録した段階です。この一件を対象にするテスト準備で解除します。")]
        public void プロジェクトを指定して記録を開始すると指定した時刻が開始時刻になります()
        {
            tested.StartedAt.Should().Be(開始時刻);
        }

        /// <summary>プロジェクトを指定して記録を開始すると指定したプロジェクトに属します。</summary>
        [Fact(Skip = "01-記録開始-02 プロジェクトを指定する開始の所属を検証する直接テストを登録した段階です。この一件を対象にするテスト準備で解除します。")]
        public void プロジェクトを指定して記録を開始すると指定したプロジェクトに属します()
        {
            tested.Project.Should().Be(開発);
        }

        /// <summary>プロジェクトを指定して開始した記録は記録中です。</summary>
        [Fact(Skip = "01-記録開始-03 プロジェクトを指定する開始の記録中の状態を検証する直接テストを登録した段階です。この一件を対象にするテスト準備で解除します。")]
        public void プロジェクトを指定して開始した記録は記録中です()
        {
            tested.IsRecording.Should().BeTrue();
        }

        /// <summary>プロジェクトを指定して記録を開始すると空でない識別子が割り当てられます。</summary>
        [Fact(Skip = "01-記録開始-04 プロジェクトを指定する開始で識別子が空でないことを検証する直接テストを登録した段階です。この一件を対象にするテスト準備で解除します。")]
        public void プロジェクトを指定して記録を開始すると空でない識別子が割り当てられます()
        {
            tested.Id.Should().NotBeEmpty();
        }

        /// <summary>同じ時刻に同じプロジェクトで開始した二つの記録には異なる識別子が割り当てられます。</summary>
        [Fact(Skip = "01-記録開始-05 プロジェクトを指定する開始で記録ごとの識別子を検証する直接テストを登録した段階です。この一件を対象にするテスト準備で解除します。")]
        public void 同じ時刻に同じプロジェクトで開始した二つの記録には異なる識別子が割り当てられます()
        {
            var 二つ目の記録 = TimeRecord.Start(開始時刻, 開発);

            二つ目の記録.Id.Should().NotBe(tested.Id);
        }
    }

    /// <summary>記録中を表すnullと終了済みの時刻の両方で復元を検証します。</summary>
    public static TheoryData<DateTimeOffset?> 復元する終了時刻 => [(DateTimeOffset?)null, 終了時刻];

    /// <summary>記録を復元すると識別子と開始時刻と終了時刻が指定した値のまま保たれます。</summary>
    /// <param name="endedAt">復元する記録の終了時刻。null は進行中を表します。</param>
    [Theory]
    [MemberData(nameof(復元する終了時刻))]
    public void 記録を復元すると識別子と開始時刻と終了時刻が指定した値のまま保たれます(DateTimeOffset? endedAt)
    {
        var 復元した記録 = new TimeRecord(記録ID, 開始時刻, endedAt);

        復元した記録.Id.Should().Be(記録ID);
        復元した記録.StartedAt.Should().Be(開始時刻);
        復元した記録.EndedAt.Should().Be(endedAt);
    }

    /// <summary>記録を開始すると空でない識別子が割り当てられます。</summary>
    [Fact]
    public void 記録を開始すると空でない識別子が割り当てられます()
    {
        tested.Id.Should().NotBeEmpty();
    }

    /// <summary>同じ時刻に開始した二つの記録には異なる識別子が割り当てられます。</summary>
    [Fact]
    public void 同じ時刻に開始した二つの記録には異なる識別子が割り当てられます()
    {
        var 二つ目の記録 = TimeRecord.Start(開始時刻);

        二つ目の記録.Id.Should().NotBe(tested.Id);
    }

    /// <summary>記録を開始すると指定した時刻が開始時刻になります。</summary>
    [Fact]
    public void 記録を開始すると指定した時刻が開始時刻になります()
    {
        tested.StartedAt.Should().Be(開始時刻);
    }

    /// <summary>記録の開始直後は終了時刻が未設定です。</summary>
    [Fact]
    public void 記録の開始直後は終了時刻が未設定です()
    {
        tested.EndedAt.Should().BeNull();
    }

    /// <summary>開始直後の記録では IsRecording が真になることを確かめます。</summary>
    [Fact]
    public void 開始した記録は記録中です()
    {
        tested.IsRecording.Should().BeTrue();
    }

    /// <summary>終了操作が返した記録では IsRecording が偽になることを確かめます。</summary>
    [Fact]
    public void 終了した記録は記録中ではありません()
    {
        tested.End(終了時刻).IsRecording.Should().BeFalse();
    }

    /// <summary>記録中の経過時間は開始から指定した時刻までです。</summary>
    [Fact]
    public void 記録中の経過時間は開始から指定した時刻までです()
    {
        tested.DurationAt(開始時刻.AddHours(26).AddMinutes(15)).Should().Be(new TimeSpan(26, 15, 0));
    }

    /// <summary>記録を終了すると指定した時刻で終了した記録が返り元の記録の終了時刻は未設定のままです。</summary>
    [Fact]
    public void 記録を終了すると指定した時刻で終了した記録が返り元の記録の終了時刻は未設定のままです()
    {
        var 終了した記録 = tested.End(終了時刻);

        終了した記録.Id.Should().Be(tested.Id);
        終了した記録.StartedAt.Should().Be(開始時刻);
        終了した記録.EndedAt.Should().Be(終了時刻);
        tested.EndedAt.Should().BeNull();
    }
}
