import type { ChildProcessByStdio } from 'node:child_process'
import type { Readable } from 'node:stream'

/**
 * 起動プロセスの標準出力から、改行まで受信した接続先URLを取得します。
 * @param server 待ち受け URL を標準出力に書き出す子プロセス。
 * @returns 完全な行から確認できる待ち受けURLの待機処理。
 * @throws Error URLが通知される前にプロセスが終了した場合、起動が失敗した場合、または待機が時間切れになった場合。
 */
export async function waitForListeningUrl(server: ChildProcessByStdio<null, Readable, Readable>): Promise<string> {
  /** この起動待ちに属する、待機が終わるまで有効な購読とタイマー。 */
  using startupResources = new DisposableStack()
  /** 受信済みの標準出力。 */
  let standardOutput = ''
  /** 失敗時の診断に使う標準エラー出力。 */
  let standardError = ''
  server.stderr.setEncoding('utf8')
  /**
   * 起動に失敗した場合の診断に、今回受信した標準エラーを含めます。
   * @param chunk 追加で受信した標準エラーの文字列。
   */
  const onErrorOutput = (chunk: string): void => { standardError += chunk }
  server.stderr.on('data', onErrorOutput)
  startupResources.defer(() => server.stderr.off('data', onErrorOutput))
  server.stdout.setEncoding('utf8')

  return await new Promise<string>((resolve, reject) => {
    /** 接続先が通知されない場合に待機を打ち切るタイマー。 */
    const startupTimeout = setTimeout(() => {
      reject(new Error(`起動URLが出力されませんでした。stdout: ${standardOutput}\nstderr: ${standardError}`))
    }, 5000)
    startupResources.defer(() => clearTimeout(startupTimeout))

    server.once('error', reject)
    startupResources.defer(() => server.off('error', reject))

    /**
     * URLを受け取る前に終了したプロセスの診断を通知します。
     * @param code 子プロセスの終了コード。シグナルで終了した場合などはnull。
     * @param signal 終了の原因となったシグナル。通常の終了ではnull。
     */
    const onClose = (code: number | null, signal: NodeJS.Signals | null): void => {
      reject(new Error(`起動プロセスが終了しました。code: ${code}, signal: ${signal}\nstderr: ${standardError}`))
    }
    server.once('close', onClose)
    startupResources.defer(() => server.off('close', onClose))

    /**
     * 完全な行に含まれる接続先URLで待機を完了します。
     * @param chunk 標準出力から今回受信した文字列。
     */
    const onOutput = (chunk: string): void => {
      standardOutput += chunk
      /** 改行まで届いた行だけを検索します。 */
      const completeOutput = standardOutput.slice(0, standardOutput.lastIndexOf('\n') + 1)
      /** 待受開始後に出力されたローカルの接続先。 */
      const url = completeOutput.match(/http:\/\/(?:localhost|127\.0\.0\.1|\[::1\]):[1-9]\d*/)?.[0]
      if (url) resolve(url)
    }
    server.stdout.on('data', onOutput)
    startupResources.defer(() => server.stdout.off('data', onOutput))
  })
}
