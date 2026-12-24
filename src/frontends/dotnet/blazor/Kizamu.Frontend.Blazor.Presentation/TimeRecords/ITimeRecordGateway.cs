using System.Collections.Immutable;
using Kizamu.Domain;

namespace Kizamu.Frontend.Blazor.Presentation.TimeRecords;

/// <summary>画面の記録操作を提供します。通信形式は境界の内側でDomainの記録へ変換します。</summary>
public interface ITimeRecordGateway
{
    /// <summary>記録中と終了済みの作業記録を取得します。</summary>
    /// <returns>取得した順序の作業記録一覧。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    Task<ImmutableArray<TimeRecord>> GetTimeRecordsAsync();

    /// <summary>プロジェクト未指定の記録を開始します。</summary>
    /// <returns>開始時刻が確定した作業記録。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    Task<TimeRecord> StartTimeRecordAsync();

    /// <summary>指定したプロジェクトの記録を開始します。</summary>
    /// <param name="project">記録を開始するプロジェクト。</param>
    /// <returns>開始時刻が確定した作業記録。</returns>
    /// <exception cref="NotSupportedException">ゲートウェイがプロジェクト指定の開始に対応していない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    Task<TimeRecord> StartTimeRecordAsync(Project project) =>
        throw new NotSupportedException("プロジェクト指定の記録開始に対応していません。");

    /// <summary>指定した作業記録を終了します。</summary>
    /// <param name="record">終了する作業記録。</param>
    /// <returns>終了時刻が確定した作業記録。</returns>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    Task<TimeRecord> EndTimeRecordAsync(TimeRecord record);

    /// <summary>指定した作業記録を削除します。進行中の記録も指定できます。</summary>
    /// <param name="record">削除する作業記録。</param>
    /// <returns>削除が確定した時点で完了するタスク。</returns>
    /// <exception cref="NotSupportedException">ゲートウェイが記録の削除に対応していない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    Task DeleteTimeRecordAsync(TimeRecord record) =>
        throw new NotSupportedException("記録の削除に対応していません。");

    /// <summary>直近に削除した作業記録を、削除前の内容のまま元に戻します。</summary>
    /// <param name="record">元に戻す、直近に削除した作業記録。</param>
    /// <returns>復元が確定した時点で完了するタスク。</returns>
    /// <exception cref="NotSupportedException">ゲートウェイが削除した記録の復元に対応していない場合。</exception>
    /// <exception cref="Kizamu.Frontend.Blazor.Presentation.Authentication.AuthenticationRequiredException">現在の利用者の認証情報が受け入れられず、再ログインが必要な場合。</exception>
    Task RestoreTimeRecordAsync(TimeRecord record) =>
        throw new NotSupportedException("削除した記録の復元に対応していません。");
}
