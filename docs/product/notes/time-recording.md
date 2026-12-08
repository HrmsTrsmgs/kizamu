# 時間記録の検討メモ

時間記録について検討した案と、当時の判断を残します。現在の動作は[コードとテスト](../concept.md#時間記録の実装とテスト)を参照してください。

## D009：再終了では終了時刻を更新する

* 2026-11-08時点の判断。Nodeの再終了テストは `b991f90` に保存済み。
* 決定：終了済み記録への再要求では終了時刻を更新し、他の記録は変更しません。
* 理由：開発者が両バックエンドを当時のNodeの動作に揃える方針を選択しました。
* 検討した別案：最初の終了時刻を保持する案も確認しました。開発者は再要求時の時刻で更新する案を選択しました。
* 根拠：開発者との合意、GitHub ProjectのKizamu項目、[ASP.NET Coreのテスト](../../../tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Application.Tests/TimeRecords/TimeRecordEndOperationTests.cs)、[Nodeのテスト](../../../tests/backends/node/timeRecords.test.ts)。当時は存在しないIDへのHTTP応答が未確定でした。[対象の特定方法](../../technical/decisions.md#d009の実装終了対象をidで取得する)は技術の決定事項を参照してください。
