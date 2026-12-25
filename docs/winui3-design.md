# WinUI 3版とクライアントの変更通知：設計たたき台

この文書は、Claudeを含む実装担当が具体設計を続けるためのたたき台です。合意済みの方向、提案、判断待ちを区別します。実装計画や新たな依存関係の承認ではありません。判断の経緯は [D026：WinUI 3版とクライアントの変更通知を構想する](decisions.md#d026winui-3版とクライアントの変更通知を構想する) を参照してください。

## 目的と範囲

**合意済み**：WinUI 3版をBlazor・Reactと同列のフロントエンドとし、既存機能と仕様に完全に追従させます。まずViewModelの方針を検討します。.NET側の共用は有力案ですが、どのViewModelや処理を共用するかは未決です。画面固有の接続と業務ロジックを区別し、業務ロジックの重複を避けます。

同じバックエンドに接続する同じ利用者のタブ・ウィンドウ、および異なる種類のクライアント間で、サーバーを経由して変更を同期します。APIとDBの状態を最終的な基準とし、通知先も認証済みの本人に限定します。ASP.NET CoreとNodeの既存APIはそれぞれ別のDBを使い、Bearer認証とRESTを備えています。

[Issue #78](https://github.com/HrmsTrsmgs/kizamu/issues/78) のスタンドアロン／サーバー接続切り替えはMVP後の別候補です。今回の相談で実装時期の変更には合意していません。GitHub Projectの「複数のクライアントで時間記録を同期する」は12月22日のキャッシュでは未着手で、現在の状態は未確認です。

## DomainとViewModelの状態

**合意済み**：Domainに `INotifyPropertyChanged`（INPC）と `INotifyCollectionChanged`（INCC）の両方を導入します。集合は内部で `ObservableCollection<T>` を使い、外部には `ReadOnlyObservableCollection<T>` を公開する方向が示されています。これらの型とインターフェースは.NET 11.0.1の参照アセンブリでは `System.ObjectModel.dll` にあり、この用途の外部依存は不要です。[読み取り専用コレクションの説明](https://learn.microsoft.com/en-us/dotnet/api/system.collections.objectmodel.readonlyobservablecollection-1)

通知のために現在の `TimeRecord` の不変性を諦めません。INPCは意味のある可変状態の所有者に使い、不変要素の変更は集合内の差し替えをINCCで伝える案があります。各モデルの可変性はその責務と意味に基づいて決めます。

**設計案**：一つのクライアントセッション内で、作業記録とプロジェクトの集合を共用し、複数のViewModelがそれを観測します。業務上の集合と規則をDomainでモデル化し、セッションの取得・保持・同期とViewModelの状態管理の責務を具体化します。BlazorとWinUIで共通の.NET Presentationを利用する構成が第一候補です。認証結果の取得、ファイル選択、描画やUIスレッドへの接続は各環境で扱います。

| 状態の変化 | 通知の設計例 |
| --- | --- |
| 記録開始の確定 | 集合に記録を追加し、INCCのAdd |
| 記録終了の確定 | 同じ識別子を持つ終了済みの不変要素へ差し替え、INCCのReplace |
| プロジェクトAからBへの所属変更 | 全集合ではReplace、Aの表示一覧から削除、Bの表示一覧へ追加 |
| 記録中の対象の変化 | その状態を持つモデルの導出プロパティ（ActiveRecord・操作可否など）をINPCで通知 |
| 一覧の再取得 | 取得結果を集合へ反映し、表示が新しい状態に追従する |

通知種別や回数、順序は具体的な契約を決める段階で確定します。集合の配置と操作、要素の同一性、フィルタ、導出値の更新通知、購読と解除の寿命も具体化が必要です。WinUIではデータバインディングにつなぎ、Blazorでは必要な購読とレンダラーへの接続を行います。たとえば外部イベントを受けるBlazorの描画には `InvokeAsync(StateHasChanged)` を使えます。[Blazorのレンダリング](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/rendering)

現行の [TimeRecorderViewModel](../src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Presentation/TimeRecords/TimeRecorderViewModel.cs) は一覧取得時に一覧を作り直し、開始応答を末尾へ追加し、終了応答を同じ識別子の位置に差し替えます。共有化の際は開始・終了・再取得の動作と失敗時の状態を確認し維持します。プロジェクト指定の同時進行は同じプロジェクトにつき1件、未指定は複数可能という規則も維持します。実装時は現行の仕様・テストと関連する未決事項を照合してください。

## 通知の基本機能とコード生成

**合意済み**：独自の `ObservableObject` の基本機能は外部ライブラリに依存せず用意します。自動実装を加えることも許容されていますが、具体方式・API・適用対象は未決です。INPC、`OnPropertyChanged`、値を比較して更新する `SetProperty`、`CallerMemberName` は検討用の例です。

**AI案**：独自Source Generatorで `[ObservableProperty]` によるpartial propertyの実装を生成する案があります。依存プロパティを通知する `[NotifyPropertyChangedFor]` も候補ですが、その機能を採るかは未決です。これらの機能は [CommunityToolkit.Mvvm](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/generators/observableproperty) にもあり、[8.4ではpartial propertyに対応](https://devblogs.microsoft.com/dotnet/announcing-the-dotnet-community-toolkit-840/)しています。C# 14の `field` を使う手書きも比較対象です。ジェネレーターそのものの採用と個々の生成機能の採用は別に判断します。Roslynをビルド時に使う案も新規依存の承認が必要です。

想定する利用側の記法例です。属性名・API・関連プロパティ通知の採否は具体設計で決めます。

```csharp
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanOperate))]
public partial bool IsBusy { get; private set; }

public bool CanOperate => !IsBusy;
```

実装例としては、変更前後を比較して同値なら通知を省き、状態更新後に `PropertyChanged` を発行します。関連プロパティの通知も採用する場合は依存先を属性で明示します。

独立した.NET 11.0.1の実験では、recordにフィールド形式のイベントを追加すると、同値の2つは等価、片方を購読すると非等価、解除すると再び等価になり、`with` は購読を引き継ぎました。[C#仕様](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/classes)も参照し、値の等価性と購読寿命を設計時に検討してください。また `ObservableCollection` の購読者が例外を送出すると、実験では要素の追加は済んでおり、後続への通知は行われず、例外が伝播しました。いずれも独立コードでの観測で、製品実装やWinUI実画面の検証ではありません。

## サーバーを介した変更通知

**要判断**：開発者はSignalRを候補に挙げ、Nodeとの互換性を必須としています。SignalRの[公式対応表](https://learn.microsoft.com/en-us/aspnet/core/signalr/supported-platforms)は公式JavaScriptクライアントを示していますが、それだけでNode側のHub実装の互換性は確立しません。Node互換Hub実装などを調査する必要があります。

**主担当の推薦・未確定**：SSE（Server-Sent Events）が第一候補です。既存のREST APIで操作し、サーバーからの一方向の変更通知を追加する用途に適しています。ASP.NET Coreでは.NET 10以降の [`TypedResults.ServerSentEvents`](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/responses?view=aspnetcore-10.0)、Nodeでは [`@fastify/sse`](https://github.com/fastify/sse)、Blazor・WinUIでは [`SseParser`](https://learn.microsoft.com/en-us/dotnet/api/system.net.serversentevents.sseparser?view=net-10.0)、ReactではBearer認証を付けられるFetchストリーミングが候補です。WebSocketも比較対象にできます。適合性と新規依存を確認し、追加前に承認を得ます。採用方式にかかわらず両サーバーで共通の通信契約を定義し、3クライアント×2サーバーの組み合わせを検証します。

構成案では各クライアントがそのセッションのDomainを保持し、サーバー通知を受けて更新します。例えば、Blazorで開始した記録を別ウィンドウのReact・WinUIで確認でき、その記録をWinUIから終了すると他の画面のタイマーと一覧が更新されます。

```mermaid
flowchart TD
    API["業務API（ASP.NET Core または Node）"]
    Blazor["Blazor"]
    React["React"]
    WinUI["WinUI 3"]
    Blazor -->|REST| API
    React -->|REST| API
    WinUI -->|REST| API
    API -->|変更通知| Blazor
    API -->|変更通知| React
    API -->|変更通知| WinUI
```

保存成功後に変更を配信する方針を前提として、通知を受けて再取得するか、変更データを配信するかは未決です。接続再開、初期取得との競合、重複、途中切断、ログイン切り替え、認証失効、プロキシ、複数サーバーの扱いを、必要な保証とともに具体化してください。列挙した課題をそのまま新たな製品要件としません。[Mediated Synchronization](https://martinfowler.com/eaaDev/MediatedSynchronization.html) も設計上の参考になります。

## 進め方と完了条件の案

1. 現行の画面・Domain・APIの契約と未決事項を照合し、同じ利用者の集合の所有者、操作、同一性と通知を具体化する。根拠は、画面ごとの状態と業務上の状態の重複を防ぐためです。
2. 共用する.NET ViewModelの範囲と、Blazor・WinUIそれぞれの表示への接続を決める。不変な記録の差し替えと導出値、購読寿命を代表例で確認する。
3. SignalRとSSEのNode互換性、認証、接続寿命と配信契約を比較し、保証と依存を選ぶ。成功保存後の通知と再取得またはデータ配信の振る舞いを明示する。
4. 合意した単位で既存の[TDD手順](ai-instructions/tdd.md)に従い、既存の開始・終了・一覧と業務規則、両APIと3クライアントの接続を検証する。実画面と接続の確認も完了条件に含める。

完了条件は提案であり、着手順・範囲・採用方式とともに開発者の判断を要します。
