using Google.Apis.Auth;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Kizamu.Backend.AspNetCore.Infrastructure.Authentication;

/// <summary>Google のトークンから、空でない JSON 文字列の sub だけを本人識別子として読み取ります。</summary>
[JsonConverter(typeof(GoogleIdentityPayloadConverter))]
internal sealed class GoogleIdentityPayload : JsonWebSignature.Payload
{
    /// <summary>トークンの sub を元の JSON 型で受け取り、数値や空文字列を識別子として採用しないようにします。</summary>
    [JsonProperty("sub", NullValueHandling = NullValueHandling.Include)]
    object? SubjectClaim
    {
        set => Subject = value is string { Length: > 0 } identifier ? identifier : null;
    }
}

/// <summary>日付のように見える sub も、元の文字列としてペイロードに渡すための変換器です。</summary>
sealed class GoogleIdentityPayloadConverter : CustomCreationConverter<GoogleIdentityPayload>
{
    /// <summary>本人識別子を元のJSON型から判定できる空のペイロードを生成します。</summary>
    /// <param name="objectType">要求された復元先の型。指定された型にかかわらずGoogleの本人確認用ペイロードを返します。</param>
    /// <returns>本人識別子を元のJSON型から受け取るペイロード。</returns>
    public override GoogleIdentityPayload Create(Type objectType) => new();

    /// <summary>ペイロードをJSONから読み取り、本人識別子の元の文字列表記を保ちます。読み取り後もリーダーの設定は変わりません。</summary>
    /// <param name="reader">ペイロードのJSONを読み取るリーダー。</param>
    /// <param name="objectType">デシリアライズ先の型。</param>
    /// <param name="existingValue">既存のデシリアライズ先の値。存在しなければnull。</param>
    /// <param name="serializer">ペイロードのデシリアライズを行うシリアライザー。</param>
    /// <returns>読み取ったペイロード。JSONがnullの場合はnull。</returns>
    public override object? ReadJson(
        JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
    {
        var dateParseHandling = reader.DateParseHandling;
        try
        {
            // 日付形式の文字列も、本人識別子として元の表記を保ちます。
            reader.DateParseHandling = DateParseHandling.None;
            return base.ReadJson(reader, objectType, existingValue, serializer);
        }
        finally
        {
            reader.DateParseHandling = dateParseHandling;
        }
    }
}
