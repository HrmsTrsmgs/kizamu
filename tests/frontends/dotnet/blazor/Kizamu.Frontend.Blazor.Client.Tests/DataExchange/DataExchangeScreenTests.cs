namespace Kizamu.Frontend.Blazor.Client.Tests.DataExchange;

/// <summary>
/// 画面から行う Word・Excel の入出力と、業務 API への反映を検証します。
/// </summary>
public sealed class DataExchangeScreenTests
{
    /// <summary>選んだ形式で空の標準ひな型を取得できることを確認します。</summary>
    /// <param name="形式">ダウンロードするファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[ひな型と本人データのダウンロード 1] MVP後。標準Wordひな型のダウンロードを画面に接続するときに解除します。")]
    [InlineData("Excel", Skip = "[ひな型と本人データのダウンロード 2] 標準Excelひな型のダウンロードを画面に接続するときに解除します。")]
    public void 形式を選んで標準ひな型をダウンロードすると未記入のファイルを取得できます(string 形式) =>
        Assert.Fail($"{形式}を選んで標準ひな型をダウンロードし、作業記録とプロジェクトの欄があることと、すべて未記入であることを確認します。");

    /// <summary>標準書式で出力されるデータの項目と利用者の範囲を確認します。</summary>
    /// <param name="形式">ダウンロードするファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[ひな型と本人データのダウンロード 3] MVP後。標準Wordで本人のデータを出力する操作を画面に接続するときに解除します。")]
    [InlineData("Excel", Skip = "[ひな型と本人データのダウンロード 4] 標準Excelで本人のデータを出力する操作を画面に接続するときに解除します。")]
    public void 本人のデータを標準ひな型に出力してダウンロードすると出力内容が本人の全データと一致します(string 形式) =>
        Assert.Fail(
            $"本人と別の利用者に異なる作業記録と登録プロジェクトを用意します。本人として標準の{形式}に出力してダウンロードし、出力した作業記録とプロジェクトが本人の全データと一致することを確認します。");

    /// <summary>利用者がアップロードしたひな型で残した欄にだけ出力できることを確認します。</summary>
    /// <param name="形式">アップロードするひな型の形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[ひな型と本人データのダウンロード 5] MVP後。Wordひな型をアップロードして使う出力操作を画面に接続するときに解除します。")]
    [InlineData("Excel", Skip = "[ひな型と本人データのダウンロード 6] Excelひな型をアップロードして使う出力操作を画面に接続するときに解除します。")]
    public void 不要な欄を削ったひな型をアップロードして出力すると残した欄だけに値が入ります(string 形式) =>
        Assert.Fail(
            $"終了済みの作業記録を用意し、終了日時欄を削除した{形式}ひな型をアップロードします。出力には終了日時欄がなく、残した開始日時欄に値が入ることを確認します。");

    /// <summary>取り込み方法の初期選択を確認します。</summary>
    /// <param name="形式">取り込むファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[取り込み方法 1] MVP後。Wordを取り込む画面で取り込み方法を選べるようにするときに解除します。")]
    [InlineData("Excel", Skip = "[取り込み方法 2] Excelを取り込む画面で取り込み方法を選べるようにするときに解除します。")]
    public void 取り込みを始めると初期状態では再構築が選ばれています(string 形式) =>
        Assert.Fail($"全項目を書いた{形式}ファイルの取り込みを始め、取り込み方法を選ぶときに再構築が初期選択になっていることを確認します。");

    /// <summary>追記の後に保存済みのデータと取り込んだデータの両方を取得できることを確認します。</summary>
    /// <param name="形式">取り込むファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[取り込み方法 3] MVP後。Wordからの追記を本人のデータの保存へ接続するときに解除します。")]
    [InlineData("Excel", Skip = "[取り込み方法 4] Excelからの追記を本人のデータの保存へ接続するときに解除します。")]
    public void 追記で取り込むと既存データを保持してファイルのデータが加わります(string 形式) =>
        Assert.Fail(
            $"保存済みの作業記録と登録プロジェクトを用意します。それらと異なる記録とプロジェクトを持つ{形式}を追記し、保存後に両方の値と所属を取得できることを確認します。");

    /// <summary>再構築で置き換わる保存範囲が本人の対象データであることを確認します。</summary>
    /// <param name="形式">取り込むファイルの形式。</param>
    [Theory]
    [InlineData("Word", Skip = "[取り込み方法 5] MVP後。Wordからの再構築を本人のデータの保存へ接続するときに解除します。")]
    [InlineData("Excel", Skip = "[取り込み方法 6] Excelからの再構築を本人のデータの保存へ接続するときに解除します。")]
    public void 再構築で取り込むと本人の対象データがファイルの内容に置き換わります(string 形式) =>
        Assert.Fail(
            $"本人と別の利用者に別々の作業記録と登録プロジェクトを用意します。本人として既存分と異なる内容の{形式}を再構築で取り込み、保存後に本人はファイルの内容、別の利用者は元の内容を取得できることを確認します。");

    /// <summary>利用する画面と業務 API の組み合わせで、指定した形式の入出力が保存までつながることを確認します。</summary>
    /// <param name="形式">入出力するファイルの形式。</param>
    /// <param name="画面">ファイルを入出力するフロントエンド。</param>
    /// <param name="業務API">画面が接続する業務 API。</param>
    [Theory]
    [InlineData("Excel", "Blazor", "ASP.NET Core", Skip = "[画面と業務APIの接続 1] BlazorとASP.NET CoreでExcelの入出力と保存が接続されたら解除します。")]
    [InlineData("Excel", "Blazor", "Node", Skip = "[画面と業務APIの接続 2] MVP後。BlazorとNodeでExcelの入出力と保存が接続されたら解除します。")]
    [InlineData("Excel", "React", "ASP.NET Core", Skip = "[画面と業務APIの接続 3] MVP後。TypeScriptでExcelの入出力を利用でき、ReactとASP.NET Coreで保存まで接続されたら解除します。")]
    [InlineData("Excel", "React", "Node", Skip = "[画面と業務APIの接続 4] MVP後。TypeScriptでExcelの入出力を利用でき、ReactとNodeで保存まで接続されたら解除します。")]
    [InlineData("Word", "Blazor", "ASP.NET Core", Skip = "[画面と業務APIの接続 5] MVP後。BlazorとASP.NET CoreでWordの入出力と保存が接続されたら解除します。")]
    [InlineData("Word", "Blazor", "Node", Skip = "[画面と業務APIの接続 6] MVP後。BlazorとNodeでWordの入出力と保存が接続されたら解除します。")]
    [InlineData("Word", "React", "ASP.NET Core", Skip = "[画面と業務APIの接続 7] MVP後。TypeScriptでWordの入出力を利用でき、ReactとASP.NET Coreで保存まで接続されたら解除します。")]
    [InlineData("Word", "React", "Node", Skip = "[画面と業務APIの接続 8] MVP後。TypeScriptでWordの入出力を利用でき、ReactとNodeで保存まで接続されたら解除します。")]
    public void 画面と業務APIを組み合わせて指定の形式で本人のデータを往復できます(string 形式, string 画面, string 業務API) =>
        Assert.Fail(
            $"{画面}を{業務API}につなぎ、本人の作業記録とプロジェクトを{形式}に出力します。取り込み後に元の値と所属が保存されることを確認します。");
}
