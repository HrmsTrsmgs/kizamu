namespace Kizamu.Frontend.Blazor.Presentation.Projects;

/// <summary>通信でプロジェクト一覧を取得できなかったことを通知します。</summary>
/// <param name="innerException">取得に失敗した原因。</param>
public sealed class ProjectListUnavailableException(Exception innerException)
    : Exception("The project list could not be confirmed.", innerException);
