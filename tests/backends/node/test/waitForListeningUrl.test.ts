import { ChildProcess } from 'node:child_process'
import { PassThrough } from 'node:stream'
import { beforeEach, test, vi } from 'vitest'
import { waitForListeningUrl as tested } from './waitForListeningUrl.js'

let server: ReturnType<typeof createServerWithWritableOutput>

beforeEach(() => {
  server = createServerWithWritableOutput()
})

test.each([
  ['最初の行に', ''],
  ['起動メッセージの次の行に', 'Starting server\n'],
])('%s起動URLが分割して出力されても、改行を受信してから完全なURLを返します', async (_, 先行出力) => {
  let completed = false
  const listeningUrl = tested(server).then((url) => {
    completed = true
    return url
  })

  server.stdout.write(`${先行出力}http://localhost:52`)
  await new Promise<void>((resolve) => setImmediate(resolve))
  const completedBeforeNewline = completed
  server.stdout.write('13\n')

  const url = await listeningUrl
  completedBeforeNewline.should.equal(false)
  url.should.equal('http://localhost:5213')
})

test('起動プロセスでエラーが発生すると呼び出し元にそのエラーを返します', async () => {
  const error = new Error('起動失敗')
  const listeningUrl = tested(server)

  server.emit('error', error)

  await listeningUrl.should.rejects.toBe(error)
})

test('URLを出力する前にプロセスが終了すると終了コードと標準エラーを通知します', async () => {
  const listeningUrl = tested(server)
  server.stderr.write('起動失敗')

  server.emit('close', 1, null)

  await listeningUrl.should.rejects.toThrow('code: 1, signal: null\nstderr: 起動失敗')
})

test('起動URLを受信できず待機時間を過ぎると、それまでの出力を含むエラーが返ります', async () => {
  vi.useFakeTimers()
  try {
    const failure = tested(server).should.rejects.toThrow('stdout: 起動中\nstderr: 診断情報')
    server.stdout.write('起動中')
    server.stderr.write('診断情報')

    await vi.advanceTimersByTimeAsync(5000)

    await failure
  } finally {
    vi.useRealTimers()
  }
})

test('起動URLを受信すると標準出力には呼び出し元の購読だけが残ります', async () => {
  const onOutput = vi.fn()
  server.stdout.on('data', onOutput)
  const listeningUrl = tested(server)

  server.stdout.write('http://localhost:5213\n')
  await listeningUrl

  server.stdout.listeners('data').should.deep.equal([onOutput])
})

test('起動前にプロセスが終了すると標準エラーには呼び出し元の購読だけが残ります', async () => {
  const onDiagnostic = vi.fn()
  server.stderr.on('data', onDiagnostic)
  const listeningUrl = tested(server)

  server.emit('close', 1, null)
  await listeningUrl.should.rejects.toThrow('起動プロセスが終了しました')

  server.stderr.listeners('data').should.deep.equal([onDiagnostic])
})

test('起動待ちがタイムアウトするとプロセスのerrorには呼び出し元の購読だけが残ります', async () => {
  vi.useFakeTimers()
  try {
    const onError = vi.fn()
    server.on('error', onError)
    const failure = tested(server).should.rejects.toThrow('起動URLが出力されませんでした')

    await vi.advanceTimersByTimeAsync(5000)
    await failure

    server.listeners('error').should.deep.equal([onError])
  } finally {
    vi.useRealTimers()
  }
})

test('起動エラーが発生するとプロセスのcloseには呼び出し元の購読だけが残ります', async () => {
  const onClose = vi.fn()
  server.once('close', onClose)
  const listeningUrl = tested(server)
  const error = new Error('起動失敗')

  server.emit('error', error)
  await listeningUrl.should.rejects.toBe(error)

  server.listeners('close').should.deep.equal([onClose])
})

test('標準出力の購読に失敗すると、それまでの購読を解除して同じエラーを返します', async () => {
  /** 最後の購読を追加できなかった理由。 */
  const error = new Error('標準出力の購読失敗')
  server.stdout.once('newListener', () => { throw error })

  await tested(server).should.rejects.toBe(error)

  server.stderr.listenerCount('data').should.equal(0)
  server.listenerCount('error').should.equal(0)
  server.listenerCount('close').should.equal(0)
})

function createServerWithWritableOutput() {
  const stdout = new PassThrough()
  const stderr = new PassThrough()
  const stdio: [null, PassThrough, PassThrough, undefined, undefined] = [null, stdout, stderr, undefined, undefined]

  return Object.assign(new ChildProcess(), { stdin: null, stdout, stderr, stdio })
}
