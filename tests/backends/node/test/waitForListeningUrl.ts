import type { ChildProcessByStdio } from 'node:child_process'
import type { Readable } from 'node:stream'

/** 起動プロセスの標準出力から、改行まで受信した接続先URLを取得します。 */
export async function waitForListeningUrl(server: ChildProcessByStdio<null, Readable, Readable>): Promise<string> {
  let standardOutput = ''
  let standardError = ''
  server.stderr.setEncoding('utf8')
  const onErrorOutput = (chunk: string): void => { standardError += chunk }
  server.stderr.on('data', onErrorOutput)
  server.stdout.setEncoding('utf8')

  let startupTimeout: ReturnType<typeof setTimeout> | undefined
  let onOutput: ((chunk: string) => void) | undefined
  let onError: ((error: Error) => void) | undefined
  let onClose: ((code: number | null, signal: NodeJS.Signals | null) => void) | undefined
  try {
    return await new Promise<string>((resolve, reject) => {
      startupTimeout = setTimeout(() => {
        reject(new Error(`起動URLが出力されませんでした。stdout: ${standardOutput}\nstderr: ${standardError}`))
      }, 5000)
      onError = reject
      server.once('error', onError)
      onClose = (code, signal) => {
        reject(new Error(`起動プロセスが終了しました。code: ${code}, signal: ${signal}\nstderr: ${standardError}`))
      }
      server.once('close', onClose)
      onOutput = (chunk: string) => {
        standardOutput += chunk
        const completeOutput = standardOutput.slice(0, standardOutput.lastIndexOf('\n') + 1)
        const url = completeOutput.match(/http:\/\/(?:localhost|127\.0\.0\.1|\[::1\]):[1-9]\d*/)?.[0]
        if (url) resolve(url)
      }
      server.stdout.on('data', onOutput)
    })
  } finally {
    clearTimeout(startupTimeout)
    if (onOutput) server.stdout.off('data', onOutput)
    server.stderr.off('data', onErrorOutput)
    if (onError) server.off('error', onError)
    if (onClose) server.off('close', onClose)
  }
}
