using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client;

/// <summary>記録画面のセッションと、認証情報ごとの記録サービスを構成します。</summary>
public static class RecordingServices
{
    extension(IServiceCollection self)
    {
        /// <summary>ルート画面ごとに独立したセッションと、HTTPで作業記録を操作するファクトリを登録します。</summary>
        public IServiceCollection AddRecordingSession() =>
            self.AddTransient<RecordingSession>()
                .AddScoped<Func<string, ITimeRecordService>>(
                    provider =>
                    {
                        var client = provider.GetRequiredService<HttpClient>();
                        return token => new TimeRecordApi(client, token);
                    });
    }
}
