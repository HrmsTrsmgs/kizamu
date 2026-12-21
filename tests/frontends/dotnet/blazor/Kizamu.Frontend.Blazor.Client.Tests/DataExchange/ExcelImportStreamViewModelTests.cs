using AwesomeAssertions;
using Kizamu.Domain;
using Kizamu.Frontend.Blazor.Client.DataExchange;

namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

using static ExcelImportTestSupport;
using static ExcelStreamTestSupport;

/// <summary>選んだExcelの入力を実行時に開く取り込みモデルの契約を検証します。</summary>
public sealed class ExcelImportStreamViewModelTests
{
    /// <summary>モデルが保存先へ渡した要求を呼び出しごとに保持します。</summary>
    readonly List<(IReadOnlyCollection<Project> Projects, IReadOnlyList<TimeRecord> Records)> 保存要求;

    /// <summary>各ケースで操作する取り込みモデルです。</summary>
    readonly ExcelImportViewModel tested;

    /// <summary>追記を観測できる保存先と初期状態の取り込みモデルを準備します。</summary>
    public ExcelImportStreamViewModelTests()
    {
        var (gateway, requests) = Arrange追記要求の受け取り();
        保存要求 = requests;
        tested = new(gateway);
    }

    /// <summary>入力を開いて追記操作を実行するとExcelの全データと所属を一つの要求に渡すことを確認します。</summary>
    [Fact]
    public async Task Excelの入力を追記で取り込むと保存先に全プロジェクトと所属記録を一括で渡します()
    {
        ArrangeExcelの追記();

        await tested.ImportAsync();

        var (プロジェクト一覧, 作業記録一覧) = 保存要求.Single();
        プロジェクト一覧.Select(it => (it.Name, it.IsArchived)).Should().BeEquivalentTo(
            new[] { ("資料作成", false), ("調査", false) });
        var 資料作成 = プロジェクト一覧.Single(it => it.Name == "資料作成");

        作業記録一覧.Should().HaveCount(2);
        var 完了した記録 = 作業記録一覧.Single(
            it => it.StartedAt == new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
        完了した記録.EndedAt.Should().Be(new DateTimeOffset(2026, 11, 30, 10, 45, 31, TimeSpan.FromHours(9)));
        完了した記録.Project.Should().BeSameAs(資料作成);

        var 進行中の記録 = 作業記録一覧.Single(
            it => it.StartedAt == new DateTimeOffset(2026, 11, 30, 13, 0, 0, TimeSpan.FromHours(9)));
        進行中の記録.EndedAt.Should().BeNull();
        進行中の記録.Project.Should().BeNull();
    }

    /// <summary>再構築を選んで取り込むときに追記要求を送らないことを確認します。</summary>
    [Fact]
    public async Task 再構築を選んでExcelを取り込んでも追記要求を送りません()
    {
        var (開く, _) = Arrange取り込み用Excel();
        tested.SelectFile(開く);
        tested.SelectMethod(ExcelImportMethod.Rebuild);

        var 例外 = await Record.ExceptionAsync(tested.ImportAsync);
        if (例外 is not null)
            例外.Should().BeOfType<NotImplementedException>();

        保存要求.Should().BeEmpty();
    }

    /// <summary>入力を指定しただけでは読み取りが始まらないことを確認します。</summary>
    [Fact]
    public void Excelの入力を指定しただけではストリームを開きません()
    {
        var (開く, 開いた入力) = Arrange取り込み用Excel();

        tested.SelectMethod(ExcelImportMethod.Append);
        tested.SelectFile(開く);

        開いた入力.Should().BeEmpty();
    }

    /// <summary>位置の移動ができないExcelの入力からも記録を取り込めることを確認します。</summary>
    [Fact]
    public async Task 位置を戻せないExcelの入力も追記で取り込めます()
    {
        ArrangeExcelの追記(forwardOnly: true);

        await tested.ImportAsync();

        var (_, 作業記録一覧) = 保存要求.Single();
        作業記録一覧.Select(it => it.StartedAt).Should().BeEquivalentTo(
            [
                new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)),
                new DateTimeOffset(2026, 11, 30, 13, 0, 0, TimeSpan.FromHours(9))
            ]);
    }

    /// <summary>追記が完了したモデルが所有していた入力を破棄することを確認します。</summary>
    [Fact]
    public async Task 追記が完了すると取り込みモデルが開いた入力は閉じられます()
    {
        var 開いた入力 = ArrangeExcelの追記();

        await tested.ImportAsync();

        開いた入力.Single().CanRead.Should().BeFalse();
    }

    /// <summary>入力の読み取りが失敗しても、開いたストリームを破棄することを確認します。</summary>
    [Fact]
    public async Task 読み取りが失敗した入力でも取り込みモデルが開いた入力は閉じられます()
    {
        var (開く, 開いた入力) = Arrange読み取りに失敗する入力();
        tested.SelectFile(開く);
        tested.SelectMethod(ExcelImportMethod.Append);

        _ = await Record.ExceptionAsync(tested.ImportAsync);

        var 入力 = 開いた入力.Single();
        入力.Failed.Should().BeTrue();
        入力.CanRead.Should().BeFalse();
    }

    /// <summary>同期読み取りできない入力からもExcelの内容を追記できることを確認します。</summary>
    [Fact(Skip = "非同期専用入力の追記をRedから確認するときに解除します。")]
    public async Task 非同期でのみ読み取れるExcelを追記で取り込めます()
    {
        Arrange非同期専用入力での追記();

        await tested.ImportAsync();

        var (プロジェクト一覧, 作業記録一覧) = 保存要求.Single();
        プロジェクト一覧.Select(it => it.Name).Should().Contain("資料作成");
        作業記録一覧.Select(it => it.StartedAt).Should().Contain(
            new DateTimeOffset(2026, 11, 30, 9, 15, 20, TimeSpan.FromHours(9)));
    }

    /// <summary>非同期読み取り専用の記入例Excelを選び、追記を選択します。</summary>
    void Arrange非同期専用入力での追記()
    {
        var bytes = ReadSample();
        tested.SelectFile(() => new AsyncOnlyInput(bytes));
        tested.SelectMethod(ExcelImportMethod.Append);
    }

    /// <summary>記入例のExcelの入力を指定し、追記を選択します。</summary>
    /// <param name="forwardOnly">位置の移動ができない入力を指定するかどうか。</param>
    /// <returns>実行中に開いた入力を記録する一覧。</returns>
    List<Stream> ArrangeExcelの追記(bool forwardOnly = false)
    {
        var (開く, 開いた入力) = Arrange取り込み用Excel(forwardOnly);
        tested.SelectFile(開く);
        tested.SelectMethod(ExcelImportMethod.Append);
        return 開いた入力;
    }
    /// <summary>同期読み取りを許さず、非同期読み取りだけを受け付ける入力です。</summary>
    /// <param name="content">入力の内容。</param>
    sealed class AsyncOnlyInput(byte[] content) : Stream
    {
        /// <summary>入力内容を保持するストリームです。</summary>
        readonly MemoryStream source = new(content, writable: false);
        /// <summary>読み取り可能かどうかを取得します。</summary>
        /// <inheritdoc/>
        public override bool CanRead => source.CanRead;
        /// <summary>位置移動には対応しません。</summary>
        /// <inheritdoc/>
        public override bool CanSeek => false;
        /// <summary>書き込みには対応しません。</summary>
        /// <inheritdoc/>
        public override bool CanWrite => false;
        /// <summary>長さの取得には対応しません。</summary>
        /// <inheritdoc/>
        public override long Length => throw new NotSupportedException();
        /// <summary>位置の取得と設定には対応しません。</summary>
        /// <inheritdoc/>
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        /// <summary>同期読み取りは利用できません。</summary>
        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        /// <summary>指定した領域へ非同期で入力を読み取ります。</summary>
        /// <inheritdoc/>
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => source.ReadAsync(buffer, cancellationToken);
        /// <summary>配列へ非同期で入力を読み取ります。</summary>
        /// <inheritdoc/>
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => source.ReadAsync(buffer, offset, count, cancellationToken);
        /// <summary>フラッシュは不要です。</summary>
        /// <inheritdoc/>
        public override void Flush() { }
        /// <summary>位置移動には対応しません。</summary>
        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        /// <summary>長さの設定には対応しません。</summary>
        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();
        /// <summary>書き込みには対応しません。</summary>
        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        /// <summary>保持する入力を破棄します。</summary>
        /// <inheritdoc/>
        protected override void Dispose(bool disposing) { if (disposing) source.Dispose(); base.Dispose(disposing); }
    }

}
