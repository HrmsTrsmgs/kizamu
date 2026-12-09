/** 画面から接続確認を依頼するための窓口。 */
export type HealthGateway = {
  /**
   * 応答によって接続先の正常性を確認します。
   * @returns 応答が正常なら true。通信エラーで Promise が拒否されることがあります。
   */
  checkHealth: () => Promise<boolean>
}
