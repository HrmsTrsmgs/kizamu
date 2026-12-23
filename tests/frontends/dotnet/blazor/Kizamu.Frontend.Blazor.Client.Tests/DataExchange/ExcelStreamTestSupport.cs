namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

/// <summary>ExcelのStream契約を直接検証するための入力を準備します。</summary>
static class ExcelStreamTestSupport
{
    /// <summary>記入例のExcelを実行時に開けるように準備し、実際に開いたストリームを記録します。</summary>
    /// <param name="forwardOnly">読み取り位置の変更を許さない入力にするかどうか。</param>
    /// <returns>入力を開く関数と、開いたストリームの一覧。</returns>
    public static (Func<Stream> Open, List<Stream> Opened) Arrange取り込み用Excel(bool forwardOnly = false) =>
        ArrangeStream(
            ReadSample(),
            forwardOnly);

    /// <summary>配布される標準Excelを実行時に開けるように準備します。</summary>
    /// <returns>入力を開く関数と、開いたストリームの一覧。</returns>
    public static (Func<Stream> Open, List<Stream> Opened) Arrange標準Excel() =>
        ArrangeStream(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "templates", "KizamuData.xlsx")));

    /// <summary>終了日時欄を省いたExcelを実行時に開けるように準備します。</summary>
    /// <param name="forwardOnly">読み取り位置の変更を許さない入力にするかどうか。</param>
    /// <returns>入力を開く関数と、開いたストリームの一覧。</returns>
    public static (Func<Stream> Open, List<Stream> Opened) Arrange指定Excel(bool forwardOnly = false) =>
        ArrangeStream(
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData",
                "CustomTimeRecordTemplateWithoutEndedAt.xlsx")),
            forwardOnly);

    /// <summary>呼び出されるたびに指定の内容を読む新しいストリームを開き、開いたストリームを記録します。</summary>
    /// <param name="bytes">入力の内容。</param>
    /// <param name="forwardOnly">読み取り位置を取得・変更できないストリームとするか。</param>
    /// <returns>入力を開く関数と、実際に開いたストリームの一覧。開いたストリームは呼び出し側が所有します。</returns>
    public static (Func<Stream> Open, List<Stream> Opened) ArrangeStream(byte[] bytes, bool forwardOnly = false)
    {
        List<Stream> opened = [];
        return (() =>
        {
            Stream stream = forwardOnly ? new ForwardOnlyStream(bytes) : new MemoryStream(bytes, writable: false);
            opened.Add(stream);
            return stream;
        }, opened);
    }

    /// <summary>読み取り時に必ず失敗する入力を開き、取得した入力を記録します。</summary>
    /// <returns>入力を開く関数と、開いた入力の一覧。</returns>
    public static (Func<Stream> Open, List<FailingReadStream> Opened) Arrange読み取りに失敗する入力()
    {
        List<FailingReadStream> opened = [];
        return (() => { var stream = new FailingReadStream(); opened.Add(stream); return stream; }, opened);
    }

    /// <summary>記入例のExcelを読み込みます。</summary>
    /// <returns>記入例の内容。</returns>
    public static byte[] ReadSample() =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "DataExchange", "TestData", "KizamuDataSample.xlsx"));

    /// <summary>読み取りの失敗を記録するストリームです。</summary>
    public sealed class FailingReadStream : Stream
    {
        /// <summary>破棄済みかどうか。</summary>
        bool disposed;
        /// <summary>破棄前は読み取り操作を受け付けます。</summary>
        public override bool CanRead => !disposed;
        /// <summary>位置の移動には対応しません。</summary>
        public override bool CanSeek => false;
        /// <summary>書き込みには対応しません。</summary>
        public override bool CanWrite => false;
        /// <summary>長さの取得には対応しません。</summary>
        /// <exception cref="NotSupportedException">この操作はサポートされません。</exception>
        public override long Length => throw new NotSupportedException();
        /// <summary>位置の取得と設定には対応しません。</summary>
        /// <exception cref="NotSupportedException">この操作はサポートされません。</exception>
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        /// <summary>バッファーをフラッシュします。</summary>
        public override void Flush() { }
        /// <summary>位置の移動には対応しません。</summary>
        /// <param name="offset">基準位置からの差分。</param>
        /// <param name="origin">基準位置。</param>
        /// <returns>変更後の位置。</returns>
        /// <exception cref="NotSupportedException">この操作はサポートされません。</exception>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        /// <summary>長さの変更には対応しません。</summary>
        /// <param name="value">指定する長さ。</param>
        /// <exception cref="NotSupportedException">この操作はサポートされません。</exception>
        public override void SetLength(long value) => throw new NotSupportedException();
        /// <summary>書き込みには対応しません。</summary>
        /// <param name="buffer">書き込む配列。</param>
        /// <param name="offset">配列の開始位置。</param>
        /// <param name="count">書き込むバイト数。</param>
        /// <exception cref="NotSupportedException">この操作はサポートされません。</exception>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        /// <summary>入力を閉じ、読み取れない状態にします。</summary>
        /// <param name="disposing">管理対象リソースを解放するかどうか。</param>
        protected override void Dispose(bool disposing) { disposed = true; base.Dispose(disposing); }
        /// <summary>読み取りが失敗したかどうか。</summary>
        public bool Failed { get; private set; }
        /// <summary>読み取りに失敗します。</summary>
        /// <param name="buffer">読み取り先の配列。</param>
        /// <param name="offset">配列の開始位置。</param>
        /// <param name="count">読み取る最大バイト数。</param>
        /// <returns>読み取ったバイト数。常に例外を送出します。</returns>
        /// <exception cref="IOException">読み取りが要求されたとき。</exception>
        public override int Read(byte[] buffer, int offset, int count) => Fail();
        /// <summary>読み取りに失敗します。</summary>
        /// <param name="buffer">読み取り先。</param>
        /// <returns>読み取ったバイト数。常に例外を送出します。</returns>
        /// <exception cref="IOException">読み取りが要求されたとき。</exception>
        public override int Read(Span<byte> buffer) => Fail();
        /// <summary>非同期読み取りに失敗します。</summary>
        /// <param name="buffer">読み取り先の配列。</param>
        /// <param name="offset">配列の開始位置。</param>
        /// <param name="count">読み取る最大バイト数。</param>
        /// <param name="cancellationToken">取り消し通知。</param>
        /// <returns>IOExceptionで失敗したタスク。</returns>
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Task.FromException<int>(Failure());
        /// <summary>非同期読み取りに失敗します。</summary>
        /// <param name="buffer">読み取り先。</param>
        /// <param name="cancellationToken">取り消し通知。</param>
        /// <returns>IOExceptionで失敗したタスク。</returns>
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => ValueTask.FromException<int>(Failure());
        /// <summary>失敗を記録して例外を返します。</summary>
        /// <returns>読み取り失敗を示す例外。</returns>
        IOException Failure() { Failed = true; return new IOException(); }
        /// <summary>失敗を記録して例外を送出します。</summary>
        /// <returns>読み取ったバイト数。常に例外を送出します。</returns>
        /// <exception cref="IOException">常に送出します。</exception>
        int Fail() => throw Failure();
    }
    /// <summary>先頭から順に読み取りができ、位置の取得や変更ができないストリームです。</summary>
    /// <param name="content">入力の内容。</param>
    sealed class ForwardOnlyStream(byte[] content) : MemoryStream(content, writable: false)
    {
        /// <summary>位置の変更をサポートしないことを示します。</summary>
        public override bool CanSeek => false;

        /// <summary>現在位置の取得と変更を許しません。</summary>
        /// <exception cref="NotSupportedException">現在位置の取得または変更が要求されたとき。</exception>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>指定位置への移動を許しません。</summary>
        /// <param name="offset">基準位置からの差分。</param>
        /// <param name="loc">基準位置。</param>
        /// <returns>変更後の位置。この操作は常に例外を送出します。</returns>
        /// <exception cref="NotSupportedException">位置の変更が要求されたとき。</exception>
        public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();
    }
}
