namespace Kizamu.Backend.AspNetCore.Application.Clockify;

/// <summary>作業記録の送信先となるClockifyのプロジェクトです。</summary>
/// <param name="WorkspaceId">送信先のワークスペースID。</param>
/// <param name="ProjectId">送信先のプロジェクトID。</param>
public sealed record ClockifyDestination(string WorkspaceId, string ProjectId);
