import type { ChildProcessByStdio } from 'node:child_process'
import type { Readable } from 'node:stream'

/**
 * 起動プロセスの標準出力から、改行まで受信した接続先URLを取得します。
 * @param server 待ち受け URL を標準出力に書き出す子プロセス。
 */
export async function waitForListeningUrl(server: ChildProcessByStdio<null, Readable, Readable>): Promise<string> {
  /** 分割して届くURLを行末まで組み立て、タイムアウト時の診断にも使う標準出力。 */
  let standardOutput = ''
  /** 起動失敗やタイムアウトを報告するときに添える標準エラーの内容。 */
  let standardError = ''
  server.stderr.setEncoding('utf8')
  server.stderr.on('data',
    /** @param chunk 子プロセスから今回受け取った出力の断片。 */
    (chunk: string) => { standardError += chunk })
  server.stdout.setEncoding('utf8')

  /** URLの取得または起動失敗が確定した時点で解除する、5秒の待機タイマー。 */
  let startupTimeout: ReturnType<typeof setTimeout> | undefined
  try {
    return await new Promise<string>((
      /** 検出した待ち受け URL を待機側に返す関数。 */
      resolve,
      /** 起動の失敗を待機側に通知する関数。 */
      reject
    ) => {
      startupTimeout = setTimeout(() => {
        reject(new Error(`起動URLが出力されませんでした。stdout: ${standardOutput}\nstderr: ${standardError}`))
      }, 5000)
      server.once('error', reject)
      server.once('close', (
        /** 子プロセスの終了コード。シグナルによる終了時は null。 */
        code,
        /** プロセスがシグナルで終了した場合のシグナル名。 */
        signal
      ) => {
        reject(new Error(`起動プロセスが終了しました。code: ${code}, signal: ${signal}\nstderr: ${standardError}`))
      })
      server.stdout.on('data', (
        /** 子プロセスから今回受け取った出力の断片。 */
        chunk: string
      ) => {
        standardOutput += chunk
        /** 最後に受信した改行までの出力。途中まで届いたポート番号の採用を防ぎます。 */
        const completeOutput = standardOutput.slice(0, standardOutput.lastIndexOf('\n') + 1)
        /** 受信済みの行から読み取れた、ループバックアドレスとポートを含む接続先。 */
        const url = completeOutput.match(/http:\/\/(?:localhost|127\.0\.0\.1|\[::1\]):[1-9]\d*/)?.[0]
        if (url) resolve(url)
      })
    })
  } finally {
    clearTimeout(startupTimeout)
  }
}
