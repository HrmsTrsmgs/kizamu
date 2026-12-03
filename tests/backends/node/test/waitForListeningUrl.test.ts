import { ChildProcess } from 'node:child_process'
import { PassThrough } from 'node:stream'
import { beforeEach, test, vi } from 'vitest'
import { waitForListeningUrl as tested } from './waitForListeningUrl.js'

/** 分割した起動メッセージや異常終了を、テスト側から通知できる子プロセスの代役。 */
let server: ReturnType<typeof createServerWithWritableOutput>

beforeEach(() => {
  server = createServerWithWritableOutput()
})

test.each([
  ['最初の行に', ''],
  ['起動メッセージの次の行に', 'Starting server\n'],
])('%s起動URLが分割して出力されても、改行を受信してから完全なURLを返します', async (
  /** テスト名に表示するケースの説明。 */
  _,
  /** URL を区切る改行より前に子プロセスから受け取る標準出力。 */
  先行出力
) => {
  /** URLの確定を待ち、改行前に確定していないかも観測する処理。 */
  const listening = arrangeTrackedListeningUrl()

  server.stdout.write(`${先行出力}http://localhost:52`)
  await 次のイベントループを待つ()
  /** 最初の断片だけを受け取った段階での解決状態。改行後の結果と区別します。 */
  const completedBeforeNewline = listening.completed
  server.stdout.write('13\n')

  /** 改行を受け取った後に確定した、ポート番号を最後まで含む接続先。 */
  const url = await listening.url
  completedBeforeNewline.should.equal(false)
  url.should.equal('http://localhost:5213')
})

test('起動プロセスでエラーが発生すると呼び出し元にそのエラーを返します', async () => {
  /** 子プロセスから通知した例外と待機側が受け取った例外の同一性を照合する値。 */
  const error = new Error('起動失敗')
  /** 起動プロセスのerrorイベントが同じ例外で通知されるかを待つ処理。 */
  const listeningUrl = tested(server)

  server.emit('error', error)

  await listeningUrl.should.rejects.toBe(error)
})

test('URLを出力する前にプロセスが終了すると終了コードと標準エラーを通知します', async () => {
  /** URLを通知する前にcloseイベントが届いた場合の失敗を待つ処理。 */
  const listeningUrl = tested(server)
  server.stderr.write('起動失敗')

  server.emit('close', 1, null)

  await listeningUrl.should.rejects.toThrow('code: 1, signal: null\nstderr: 起動失敗')
})

test('起動URLを受信できず待機時間を過ぎると、それまでの出力を含むエラーが返ります', async () => {
  try {
    /** タイマーを進める前に登録し、期限切れ時の標準出力・標準エラーを照合する検証。 */
    const failure = arrangePendingStartupWithFakeTimers().should.rejects.toThrow('stdout: 起動中\nstderr: 診断情報')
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

/** テスト時計でタイムアウトを制御できる状態で起動URLの待機を始めます。 */
function arrangePendingStartupWithFakeTimers() {
  vi.useFakeTimers()
  return tested(server)
}

/** URLを待つ間に、待機が解決したかも別途参照できるようにします。 */
function arrangeTrackedListeningUrl() {
  /** URLの確定前後を区別する状態。 */
  let completed = false
  /** URLが確定した時点を記録する待機処理。 */
  const url = tested(server).then(/** @param value 確定したURL。 */ value => {
    completed = true
    return value
  })
  return {
    url,
    /** 現在までにURLが確定したかを返します。 */
    get completed() { return completed },
  }
}

/** Promiseの解決を含む現在のイベントループの処理を待ちます。 */
function 次のイベントループを待つ() {
  return new Promise<void>(/** @param resolve 次のイベントループで待機を終える関数。 */ resolve => setImmediate(resolve))
}

/** 実プロセスを起動せず、標準出力・標準エラーへ分割して書き込めるChildProcessを用意します。 */
function createServerWithWritableOutput() {
  /** 起動メッセージやURLの断片を読み取り側へ届けるストリーム。 */
  const stdout = new PassThrough()
  /** 起動中の診断文を標準出力とは別に届けるストリーム。 */
  const stderr = new PassThrough()
  /** 子プロセスの標準出力・標準エラーに、テストが書き込むストリームを対応付けます。 */
  const stdio: [null, PassThrough, PassThrough, undefined, undefined] = [null, stdout, stderr, undefined, undefined]

  return Object.assign(new ChildProcess(), {
    /** 入力を使わないテスト用子プロセスの標準入力。 */
    stdin: null,
    /** 待ち受け URL を送るテスト用の標準出力。 */
    stdout,
    /** 起動失敗の詳細を送るテスト用の標準エラー出力。 */
    stderr,
    /** 子プロセスの標準入出力をファイル記述子順に並べた組。 */
    stdio
  })
}
