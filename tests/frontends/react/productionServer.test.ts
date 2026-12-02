// @vitest-environment node
import { execFile, spawn, type ChildProcessByStdio } from 'node:child_process'
import { mkdtemp, rm, writeFile } from 'node:fs/promises'
import { createServer, type Server } from 'node:http'
import { basename, join } from 'node:path'
import type { Readable } from 'node:stream'
import { fileURLToPath } from 'node:url'
import { promisify } from 'node:util'
import { beforeAll, describe, test } from 'vitest'

test('公開用サーバーは設定した業務APIへ同一オリジンの要求を中継します', async () => {
  /** 中継先が受け取ったパスとクエリを本文に返し、ステータス201も転送されるか確認するHTTPサーバー。 */
  const backend = createServer((
    /** クライアントから受け取った HTTP 要求。 */
    request,
    /** 転送先の代役がステータスと JSON 本文を書き込む HTTP 応答。 */
    response
  ) => {
    response.writeHead(201, { 'content-type': 'application/json' })
    response.end(JSON.stringify({
      /** バックエンドが受け取るパスとクエリ文字列。 */
      path: request.url
    }))
  })
  await withBackend(backend, async (
    /** 中継先サーバーの待ち受け URL。 */
    backendUrl
  ) => {
    await withListeningServer(backendUrl, async (
      /** テスト用サーバーが実際に待ち受けを開始した URL。 */
      listeningUrl
    ) => {
      /** 公開用サーバーを経由して取得した業務APIの応答。 */
      const response = await fetch(`${listeningUrl}/api/time-records?project=sample`, { signal: AbortSignal.timeout(3000) })

      response.status.should.equal(201)
      ;(response.headers.get('content-type') ?? '').should.include('application/json')
      ;(await response.json()).should.deep.equal({
        /** バックエンドが受け取るパスとクエリ文字列。 */
        path: '/api/time-records?project=sample'
      })
    })
  })
}, 30000)

test('公開用サーバーは要求のメソッド・ホスト・ヘッダーと本文を業務APIへ中継します', async () => {
  /** 転送された要求の内容を受信できるローカルの業務APIの代役。 */
  const backend = createServer(async (
    /** 中継されてきた要求。 */
    request,
    /** 実際に受信した要求の内容を返す応答。 */
    response
  ) => {
    request.setEncoding('utf8')
    /** バックエンドが受け取った本文の全体。 */
    let body = ''
    for await (const chunk of request) body += chunk
    response.writeHead(200, { 'content-type': 'application/json' })
    response.end(JSON.stringify({
      /** 実際に受け取った要求メソッド。 */
      method: request.method,
      /** 中継先が指定されたHost。 */
      host: request.headers.host,
      /** 要求元から受け取った任意のヘッダー。 */
      header: request.headers['x-example'],
      body
    }))
  })
  await withBackend(backend, async (
    /** 中継先サーバーの待ち受け URL。 */
    backendUrl
  ) => {
    await withListeningServer(backendUrl, async (
      /** 公開用サーバーの待ち受け URL。 */
      listeningUrl
    ) => {
      /** 公開用サーバー経由のPOST応答。 */
      const response = await fetch(`${listeningUrl}/api/time-records`, {
        method: 'POST',
        headers: { 'x-example': 'sample' },
        body: '記録本文',
        signal: AbortSignal.timeout(3000)
      })

      ;(await response.json()).should.deep.equal({
        method: 'POST',
        host: new URL(backendUrl).host,
        header: 'sample',
        body: '記録本文'
      })
    })
  })
}, 30000)

test.each(['http:', 'https:'])('中継先への%s接続が失敗すると502を返します', async (
  /** 接続先に指定する通信プロトコル。 */
  protocol
) => {
  /** 接続を直ちに切断することで通信エラーを起こすローカルの代役。 */
  const backend = createServer()
  backend.on('connection', socket => socket.destroy())
  await withBackend(backend, async (
    /** 切断する中継先が待ち受けているURL。 */
    backendUrl
  ) => {
    await withListeningServer(backendUrl.replace('http:', protocol), async (
      /** 公開用サーバーの待ち受けURL。 */
      listeningUrl
    ) => {
      /** 中継先へ接続できなかった場合のHTTP応答。 */
      const response = await fetch(`${listeningUrl}/api/health`, { signal: AbortSignal.timeout(3000) })

      response.status.should.equal(502)
    })
  })
}, 30000)

/**
 * ローカルの中継先を起動して空きポートのURLを渡し、検証後に停止します。
 * @param backend 中継先の代役。
 * @param verify 中継先のURLへ要求を送る検証。
 */
async function withBackend(backend: Server, verify: (/** 中継先の待ち受け URL。 */ backendUrl: string) => Promise<void>) {
  await new Promise<void>(
    /** @param resolve バックエンドの待ち受け開始を知らせる関数。 */
    (resolve) => backend.listen(0, '127.0.0.1', resolve))
  try {
    /** OSが割り当てたバックエンド用ポートを取得するための待受情報。 */
    const backendAddress = backend.address()
    if (!backendAddress || typeof backendAddress === 'string') throw new Error('業務APIのポートを取得できませんでした')

    await verify(`http://127.0.0.1:${backendAddress.port}`)
  } finally {
    await new Promise<void>(
      /**
       * @param resolve プロセスまたはサーバーの停止完了を知らせる関数。
       * @param reject バックエンドの停止に失敗した原因を待機側に返す関数。
       */
      (resolve, reject) => backend.close(
      /** @param error テスト用バックエンドが停止に失敗した場合のエラー。 */
      (error) => error ? reject(error) : resolve()))
  }
}

describe('公開用サーバーの静的成果物配信', () => {
  /** 静的成果物の各テストで共用する、起動済みの公開用サーバーのURL。 */
  let listeningUrl: string

  beforeAll(async () => {
    /** テストを起動したnpmでReactの配布ファイルをビルドするためのエントリーポイント。 */
    const npmEntry = process.env.npm_execpath
    if (!npmEntry) throw new Error('npm経由でテストを実行してください')
    await promisify(execFile)(process.execPath, [npmEntry, 'run', 'build', '--workspace=kizamu-frontend-react'])

    /** 配布ファイルの検証中だけ起動するサーバー。グループ終了時に停止します。 */
    const server = await startListeningServer('http://127.0.0.1:1')
    listeningUrl = server.url
    return server.close
  }, 90000)

  test('ルートへアクセスするとReactの画面を配信します', async () => {
    /** ルートのHTML本文とメディア型を確認する応答。 */
    const page = await fetch(listeningUrl, { signal: AbortSignal.timeout(3000) })
    page.status.should.equal(200)
    ;(page.headers.get('content-type') ?? '').should.match(/text\/html/)
    ;(await page.text()).should.include('<title>Kizamu</title>')
  })

  test('ルートへのクエリ付きURLでも同じ画面を配信します', async () => {
    /** クエリ付きURLの本文を比較する基準となるルートの応答。 */
    const page = await fetch(listeningUrl, { signal: AbortSignal.timeout(3000) })
    /** クエリを付けても同じHTMLが配信されるかを確かめる応答。 */
    const pageWithQuery = await fetch(`${listeningUrl}/?x=1`, { signal: AbortSignal.timeout(3000) })

    pageWithQuery.status.should.equal(200)
    ;(await pageWithQuery.text()).should.equal(await page.text())
  })

  test('画面から参照されるReactのJavaScriptを配信します', async () => {
    /** 配布したHTMLからJavaScriptの実際の参照先を取り出すための応答。 */
    const page = await fetch(listeningUrl, { signal: AbortSignal.timeout(3000) })
    /** ビルド後のHTMLが参照しているJavaScriptのパス。 */
    const scriptPath = (await page.text()).match(/<script[^>]+src="(\/assets\/[^"]+)"/)?.[1]
    if (!scriptPath) throw new Error('画面にReactのJavaScriptの参照がありません')

    /** HTMLから取り出したパスで取得し、メディア型と内容を確認するスクリプト。 */
    const script = await fetch(new URL(scriptPath, listeningUrl), { signal: AbortSignal.timeout(3000) })
    script.status.should.equal(200)
    ;(script.headers.get('content-type') ?? '').should.match(/javascript/)
    ;(await script.text()).length.should.be.greaterThan(0)
  })

  test('画面から参照されるCSSを配信します', async () => {
    /** ビルド済みのCSSがどのURLから配信されるかを読むためのHTML。 */
    const page = await fetch(listeningUrl, { signal: AbortSignal.timeout(3000) })
    /** 実際のlink要素から抽出したスタイルシートの配信先。 */
    const stylesheetPath = (await page.text()).match(/<link\b(?=[^>]*\brel="stylesheet")[^>]*\bhref="([^"]+)"/)?.[1]
    if (!stylesheetPath) throw new Error('画面にCSSの参照がありません')

    /** 参照先URLから取得し、CSSのメディア型と本文を確認する応答。 */
    const stylesheet = await fetch(new URL(stylesheetPath, listeningUrl), { signal: AbortSignal.timeout(3000) })
    stylesheet.status.should.equal(200)
    ;(stylesheet.headers.get('content-type') ?? '').should.match(/text\/css/)
    ;(await stylesheet.text()).length.should.be.greaterThan(0)
  })

  test('PNG画像を画像として配信します', async () => {
    /** 配信前後で全バイトを照合できる、1ピクセルのPNG。 */
    const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/a2QAAAAASUVORK5CYII=', 'base64')
    await withPngFixture(png, async (
      /** テスト用 PNG を要求する公開パス。 */
      imagePath
    ) => {
      /** 一時配置した画像をHTTPで取得した応答。元のPNGと内容を比較します。 */
      const image = await fetch(new URL(imagePath, listeningUrl), { signal: AbortSignal.timeout(3000) })
      image.status.should.equal(200)
      ;(image.headers.get('content-type') ?? '').should.match(/image\/png/)
      Buffer.from(await image.arrayBuffer()).should.deep.equal(png)
    })
  })
})

/**
 * 配布先にテスト用PNGを一時配置し、検証終了時に作成したディレクトリを片付けます。
 * @param png 静的配信でバイト列を照合するための PNG データ。
 * @param verify 準備したテスト環境を使って期待結果を確認する処理。
 */
async function withPngFixture(png: Buffer, verify: (/** テスト用 PNG を要求する公開パス。 */ imagePath: string) => Promise<void>) {
  /** 静的サーバーが配信する、Reactのビルド成果物のルート。 */
  const distPath = fileURLToPath(new URL('../../../src/frontends/react/dist/', import.meta.url))
  /** 他のケースの成果物と混ざらないよう、この画像専用に作成するディレクトリ。 */
  const fixturePath = await mkdtemp(join(distPath, 'image-test-'))
  try {
    await writeFile(join(fixturePath, 'sample.png'), png)
    await verify(`/${basename(fixturePath)}/sample.png`)
  } finally {
    await rm(fixturePath, { recursive: true })
  }
}

/**
 * 指定した業務APIへ中継する配信サーバーを起動し、検証後は終了まで待ちます。
 * @param apiBaseUrl 公開用サーバーが API 要求を転送するバックエンドのベース URL。
 * @param verify 準備したテスト環境を使って期待結果を確認する処理。
 */
async function withListeningServer(apiBaseUrl: string, verify: (/** テスト用サーバーが実際に待ち受けを開始した URL。 */ listeningUrl: string) => Promise<void>) {
  /** 検証先のURLと停止処理を一緒に保持する起動済みの配信サーバー。 */
  const server = await startListeningServer(apiBaseUrl)
  try {
    await verify(server.url)
  } finally {
    await server.close()
  }
}

/**
 * 空きポートで公開用サーバーを起動し、待受URLと子プロセスを終了する操作を返します。
 * @param apiBaseUrl 公開用サーバーが API 要求を転送するバックエンドのベース URL。
 */
async function startListeningServer(apiBaseUrl: string) {
  /** このテストを起動したnpmから、公開用サーバーの起動スクリプトを呼ぶためのパス。 */
  const npmEntry = process.env.npm_execpath
  if (!npmEntry) throw new Error('npm経由でテストを実行してください')
  /** 中継先と空きポートを環境変数で指定して起動した公開用サーバーのプロセス。 */
  const server = spawn(process.execPath, [npmEntry, 'run', 'start', '--workspace=kizamu-frontend-react'], {
    env: {
      ...process.env,
      /** 子プロセスの待ち受けポート。0 で空きポートを割り当てる。 */
      PORT: '0',
      /** 公開用サーバーの API 転送先として与えるベース URL。 */
      API_BASE_URL: apiBaseUrl
    },
    stdio: ['ignore', 'pipe', 'pipe'],
    windowsHide: true,
    detached: process.platform !== 'win32',
  })
  /** 停止要求後に子プロセスと入出力が実際に閉じるまで待つ通知。 */
  const closed = new Promise<void>(
    /** @param resolve プロセスまたはサーバーの停止完了を知らせる関数。 */
    (resolve) => server.once('close', () => resolve()))
  /** 起動した子プロセスのツリーを終了し、closeイベントの完了まで待つ処理。 */
  const close = async () => {
    if (server.pid && server.exitCode === null && server.signalCode === null) {
      if (process.platform === 'win32') {
        await promisify(execFile)('taskkill', ['/pid', String(server.pid), '/T', '/F'])
      } else {
        process.kill(-server.pid, 'SIGTERM')
      }
    }
    await closed
  }
  try {
    return {
      /** API クライアントが要求を送る URL。 */
      url: await waitForListeningUrl(server),
      /** テスト用のサーバープロセスを終了し、停止を待つ。 */
      close
    }
  } catch (
    /** サーバーの起動確認中に発生し、後始末のあと呼び出し元に伝える例外。 */
    error) {
    await close()
    throw error
  }
}

/**
 * 子プロセスの出力から待受URLを取得します。起動失敗、早期終了、15秒のタイムアウトは失敗として返します。
 * @param server 待ち受け URL を標準出力に書き出す子プロセス。
 */
async function waitForListeningUrl(server: ChildProcessByStdio<null, Readable, Readable>): Promise<string> {
  /** 待受URLの検出と、起動失敗時の診断に使う標準出力と標準エラーの内容。 */
  let output = ''
  /** 待受URLが確定すれば解除する、15秒の起動待ちタイマー。 */
  let startupTimeout: ReturnType<typeof setTimeout> | undefined
  try {
    return await new Promise<string>((
      /** 検出した待ち受け URL を待機側に返す関数。 */
      resolve,
      /** 起動の失敗を待機側に通知する関数。 */
      reject
    ) => {
      startupTimeout = setTimeout(() => reject(new Error(`起動URLが出力されませんでした: ${output}`)), 15000)
      server.once('error', reject)
      server.once('close',
        /** @param code 子プロセスの終了コード。シグナルによる終了時は null。 */
        (code) => reject(new Error(`公開用サーバーが終了しました (${code}): ${output}`)))
      /**
       * 標準出力・標準エラーを同じバッファに取り込み、待受URLの通知を検出します。
       * @param chunk 子プロセスから今回受け取った出力の断片。
       */
      const onData = (chunk: Buffer) => {
        output += chunk.toString()
        /** 起動出力から検出した、ループバックのホストとポートを含むURL。 */
        const url = output.match(/http:\/\/(?:localhost|127\.0\.0\.1|\[::1\]):[1-9]\d*/)?.[0]
        if (url) resolve(url)
      }
      server.stdout.on('data', onData)
      server.stderr.on('data', onData)
    })
  } finally {
    clearTimeout(startupTimeout)
  }
}
