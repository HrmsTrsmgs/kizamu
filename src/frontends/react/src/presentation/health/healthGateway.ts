/** 画面から接続確認を依頼するための窓口。 */
export type HealthGateway = {
  /** 応答が正常なら true を返します。通信エラーで Promise が拒否されることがあります。 */
  checkHealth: () => Promise<boolean>
}
