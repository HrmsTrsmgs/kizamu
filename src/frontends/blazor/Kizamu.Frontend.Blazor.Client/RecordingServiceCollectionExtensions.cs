using Kizamu.Frontend.Blazor.Infrastructure.TimeRecords;
using Kizamu.Frontend.Blazor.Presentation;
using Kizamu.Frontend.Blazor.Presentation.TimeRecords;

namespace Kizamu.Frontend.Blazor.Client;

/// <summary>記録画面のセッションと、認証情報ごとの記録サービスを構成します。</summary>
public static class RecordingServiceCollectionExtensions
{
    extension(IServiceCollection self)
    {
        /// <summary>ルート画面ごとに独立したセッションと、HTTPで作業記録を操作するファクトリを登録します。</summary>
        public IServiceCollection AddRecordingViewSession() =>
            self.AddTransient<RecordingViewSession>()
                .AddScoped<Func<string, ITimeRecordGateway>>(
                    provider =>
                    {
                        var client = provider.GetRequiredService<HttpClient>();
                        return token => new TimeRecordApiClient(client, token);
                    });
    }
}
