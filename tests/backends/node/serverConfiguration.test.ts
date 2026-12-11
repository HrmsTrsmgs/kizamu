import { afterEach, beforeEach, test, vi } from 'vitest'

/** サーバーの起動処理が呼んだ待受条件を、モジュール読み込みの後に照合します。 */
const { listen } = vi.hoisted(() => ({
  /** 待ち受けを開始せず、起動時のホストとポートを観測する代役。 */
  listen: vi.fn<(/** サーバー起動時に渡された待ち受けアドレスとポート。 */ options: {
    /** 業務APIが待ち受けるアドレス。 */
    host: string,
    /** 環境変数または既定値から決まったポート番号。 */
    port: number
  }) => Promise<string>>(),
}))

vi.mock('../../../src/backends/node/app.js', () => ({
  /**
   * 待ち受け設定を観測するためのアプリを返す。
   * @returns 待ち受け処理を観測するlistenの代役を持つアプリ。
   */
  createApp: () => ({
    /** サーバーの待ち受け開始時に渡される設定を記録する代役。 */
    listen
  }),
}))

beforeEach(() => {
  vi.resetModules()
  vi.stubEnv('HOST', undefined)
  listen.mockReset()
  listen.mockResolvedValue('http://localhost')
  vi.spyOn(console, 'log').mockImplementation(() => {})
})

afterEach(() => {
  vi.unstubAllEnvs()
  vi.restoreAllMocks()
})

test.each([
  {
    /** テスト結果に表示する入力条件。 */
    condition: '未設定',
    /** テストで与える待ち受けポート。 */
    port: undefined,
    /** 数値に変換して待ち受け処理へ渡すポート。 */
    expected: 5213
  },
  {
    /** テスト結果に表示する入力条件。 */
    condition: '指定済み',
    /** テストで与える待ち受けポート。 */
    port: '5313',
    /** 数値に変換して待ち受け処理へ渡すポート。 */
    expected: 5313
  },
])('PORTが$conditionの場合にポート$expectedで待ち受けます', async ({ port, expected }) => {
  vi.stubEnv('PORT', port)

  await import('../../../src/backends/node/server.js')

  listen.mock.calls.should.toStrictEqual([[{
    /** 待ち受け先として期待するホスト名。 */
    host: 'localhost',
    /** 待ち受け設定に渡ると期待する数値のポート。 */
    port: expected
  }]])
})
