import { constants as HttpStatus } from 'node:http2'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { test } from 'vitest'
import { waitForListeningUrl } from './test/waitForListeningUrl.js'

test('Node版の業務APIを空きポートで起動すると、出力されたURLで正常性を確認できます', async () => {
  await withListeningServer(async (
    /** テスト用サーバーが実際に待ち受けを開始した URL。 */
    listeningUrl
  ) => {
    /** 起動時に出力されたURLで稼働確認にアクセスした応答。 */
    const response = await fetch(`${listeningUrl}/api/health`, { signal: AbortSignal.timeout(3000) })

    response.status.should.equal(HttpStatus.HTTP_STATUS_OK)
  })
}, 10000)

test('待受アドレスに0.0.0.0を指定すると別のアドレスから業務APIに接続できます', async () => {
  await withListeningServer(async (
    /** テスト用サーバーが実際に待ち受けを開始した URL。 */
    listeningUrl
  ) => {
    /** OSが選んだポート。ホスト名だけを変えて同じサーバーに接続します。 */
    const port = new URL(listeningUrl).port
    /** ループバックの別アドレスからアクセスした応答。全インターフェイスで待ち受けたかを確かめます。 */
    const response = await fetch(`http://127.0.0.2:${port}/api/health`, { signal: AbortSignal.timeout(3000) })

    response.status.should.equal(HttpStatus.HTTP_STATUS_OK)
  }, '0.0.0.0')
}, 10000)

/**
 * ビルド済みAPIを空きポートで起動し、検証後は子プロセスの終了まで待ちます。
 * @param verify 標準出力で通知された待受URLに対して行う検証。
 * @param host 子プロセスに渡す待受アドレス。省略するとAPIの既定値を使います。
 * @returns 待ち受けURLでの検証と子プロセスの終了が完了するまでの待機処理。
 */
async function withListeningServer(verify: (/** テスト用サーバーが実際に待ち受けを開始した URL。 */ listeningUrl: string) => Promise<void>, host?: string) {
  /** テストが実際に起動する、ビルド済み業務APIのエントリーポイント。 */
  const serverEntry = fileURLToPath(new URL('../../../src/backends/node/dist/server.js', import.meta.url))
  /** OSにポートを割り当てさせ、標準出力で待受URLを知らせる子プロセス。 */
  const server = spawn(process.execPath, [serverEntry], {
    env: {
      ...process.env,
      /** 子プロセスが待ち受けるホストを指定する環境変数。 */
      HOST: host,
      /** 子プロセスの待ち受けポート。0 で空きポートを割り当てる。 */
      PORT: '0'
    },
    stdio: ['ignore', 'pipe', 'pipe'],
    windowsHide: true,
  })
  /** 検証の成否にかかわらず、子プロセスと標準入出力が閉じるまで待つための通知。 */
  const closed = new Promise<void>(
    /** @param resolve プロセスまたはサーバーの停止完了を知らせる関数。 */
    (resolve) => server.once('close', () => resolve()))
  try {
    /** 子プロセスが起動完了時に出力した、検証先のURL。 */
    const listeningUrl = await waitForListeningUrl(server)
    await verify(listeningUrl)
  } finally {
    if (server.exitCode === null && server.signalCode === null) server.kill()
    await closed
  }
}
