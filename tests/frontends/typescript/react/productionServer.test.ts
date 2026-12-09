// @vitest-environment node
import { execFile, spawn, type ChildProcessByStdio } from 'node:child_process'
import { mkdtemp, rm, writeFile } from 'node:fs/promises'
import { createServer, type Server } from 'node:http'
import { constants as HttpStatus } from 'node:http2'
import { basename, join } from 'node:path'
import type { Readable } from 'node:stream'
import { fileURLToPath } from 'node:url'
import { promisify } from 'node:util'
import { beforeAll, describe, test } from 'vitest'

test('公開用サーバーは設定した業務APIへ同一オリジンの要求を中継します', async () => {
  await withProxyServer(createPathEchoBackend(HttpStatus.HTTP_STATUS_CREATED), async (
    /** 公開用サーバーの待ち受けURL。 */
    listeningUrl
  ) => {
    /** 公開用サーバーを経由して取得した業務APIの応答。 */
    const response = await fetch(`${listeningUrl}/api/time-records?project=sample`, { signal: AbortSignal.timeout(3000) })

    response.status.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    ;(response.headers.get('content-type') ?? '').should.include('application/json')
    ;(await response.json()).should.deep.equal({ path: '/api/time-records?project=sample' })
  })
}, 30000)

/**
 * 指定されたステータスと、受け取ったパス・クエリを返す業務APIの代役を作ります。
 * @param statusCode 中継先が返すHTTPステータス。
 * @returns 受信した要求先を応答に含める、起動前のHTTPサーバー。
 */
function createPathEchoBackend(statusCode: number) {
  return createServer((
    /** 公開用サーバーから中継された要求。 */
    request,
    /** 到着先のパスとクエリをJSONで返す応答。 */
    response
  ) => {
    response.writeHead(statusCode, { 'content-type': 'application/json' })
    response.end(JSON.stringify({
      /** バックエンドが受け取ったパスとクエリ。 */
      path: request.url
    }))
  })
}

test('公開用サーバーは要求のメソッド・ホスト・ヘッダーと本文を業務APIへ中継します', async () => {
  await withProxyServer(createRequestEchoBackend(), async (
    /** 公開用サーバーの待ち受けURL。 */
    listeningUrl,
    /** 上流の業務APIの待ち受けURL。 */
    backendUrl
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
}, 30000)

/**
 * 要求のメソッド、Host、任意のヘッダーと本文を返す業務APIの代役を作ります。
 * @returns 中継された要求内容をJSON応答として返す、起動前のHTTPサーバー。
 */
function createRequestEchoBackend() {
  return createServer(async (
    /** 中継されてきた要求。 */
    request,
    /** 実際に受信した要求の内容を返す応答。 */
    response
  ) => {
    request.setEncoding('utf8')
    /** バックエンドが受け取った本文の全体。 */
    let body = ''
    for await (const
      /** 受信した要求本文の一部分。到着順に連結します。 */
      chunk of request) body += chunk
    response.writeHead(HttpStatus.HTTP_STATUS_OK, { 'content-type': 'application/json' })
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
}

test.each(['http:', 'https:'] as const)('中継先への%s接続が失敗すると502を返します', async (
  /** 接続先に指定する通信プロトコル。 */
  protocol
) => {
  await withProxyServer(createDisconnectingBackend(), async (
    /** 公開用サーバーの待ち受けURL。 */
    listeningUrl
  ) => {
    /** 中継先へ接続できなかった場合のHTTP応答。 */
    const response = await fetch(`${listeningUrl}/api/health`, { signal: AbortSignal.timeout(3000) })

    response.status.should.equal(HttpStatus.HTTP_STATUS_BAD_GATEWAY)
  }, protocol)
}, 30000)

/**
 * 接続直後に切断し、業務APIとの通信に失敗する前提を作ります。
 * @returns 中継先への接続が成立した直後に切断する、起動前のHTTPサーバー。
 */
function createDisconnectingBackend() {
  /** 接続を直ちに切断することで通信エラーを起こすローカルの代役。 */
  const backend = createServer()
  backend.on('connection', /** @param socket 中継先へ接続したソケット。 */ socket => socket.destroy())
  return backend
}

describe('公開用サーバーの静的成果物配信', () => {
  /** 静的成果物の各テストで共用する、起動済みの公開用サーバーのURL。 */
  let listeningUrl: string
  /** 配信前後で全バイトを照合できる1ピクセルのPNG。 */
  const onePixelPng = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/a2QAAAAASUVORK5CYII=', 'base64')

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
    page.status.should.equal(HttpStatus.HTTP_STATUS_OK)
    ;(page.headers.get('content-type') ?? '').should.match(/text\/html/)
    ;(await page.text()).should.include('<title>Kizamu</title>')
  })

  test('ルートへのクエリ付きURLでも同じ画面を配信します', async () => {
    /** クエリ付きURLの本文を比較する基準となるルートの応答。 */
    const page = await fetch(listeningUrl, { signal: AbortSignal.timeout(3000) })
    /** クエリを付けても同じHTMLが配信されるかを確かめる応答。 */
    const pageWithQuery = await fetch(`${listeningUrl}/?x=1`, { signal: AbortSignal.timeout(3000) })

    pageWithQuery.status.should.equal(HttpStatus.HTTP_STATUS_OK)
    ;(await pageWithQuery.text()).should.equal(await page.text())
  })

  test('画面から参照されるReactのJavaScriptを配信します', async () => {
    /** HTMLに記載されたJavaScriptのURLから取得した応答。 */
    const script = await fetch(await getPageAssetUrl(listeningUrl, 'script'), { signal: AbortSignal.timeout(3000) })
    script.status.should.equal(HttpStatus.HTTP_STATUS_OK)
    ;(script.headers.get('content-type') ?? '').should.match(/javascript/)
    ;(await script.text()).length.should.be.greaterThan(0)
  })

  test('画面から参照されるCSSを配信します', async () => {
    /** HTMLに記載されたCSSのURLから取得した応答。 */
    const stylesheet = await fetch(await getPageAssetUrl(listeningUrl, 'stylesheet'), { signal: AbortSignal.timeout(3000) })
    stylesheet.status.should.equal(HttpStatus.HTTP_STATUS_OK)
    ;(stylesheet.headers.get('content-type') ?? '').should.match(/text\/css/)
    ;(await stylesheet.text()).length.should.be.greaterThan(0)
  })

  test('PNG画像を画像として配信します', async () => {
    await withPngFixture(onePixelPng, async (
      /** テスト用 PNG を要求する公開パス。 */
      imagePath
    ) => {
      /** 一時配置した画像をHTTPで取得した応答。元のPNGと内容を比較します。 */
      const image = await fetch(new URL(imagePath, listeningUrl), { signal: AbortSignal.timeout(3000) })
      image.status.should.equal(HttpStatus.HTTP_STATUS_OK)
      ;(image.headers.get('content-type') ?? '').should.match(/image\/png/)
      Buffer.from(await image.arrayBuffer()).should.deep.equal(onePixelPng)
    })
  })

  /**
   * 配布先にテスト用PNGを一時配置し、検証終了時に作成したディレクトリを片付けます。
   * @param png 静的配信でバイト列を照合するための PNG データ。
   * @param verify 準備したテスト環境を使って期待結果を確認する処理。
   * @returns 画像の検証と一時ファイルの後始末が完了するまでの待機処理。
   */
  async function withPngFixture(png: Buffer, verify: (/** テスト用 PNG を要求する公開パス。 */ imagePath: string) => Promise<void>) {
    /** 静的サーバーが配信する、Reactのビルド成果物のルート。 */
    const distPath = fileURLToPath(new URL('../../../../src/frontends/typescript/react/dist/', import.meta.url))
    /** 他のケースの成果物と混ざらないよう、この画像専用に作成するディレクトリ。 */
    const fixturePath = await mkdtemp(join(distPath, 'image-test-'))
    try {
      await writeFile(join(fixturePath, 'sample.png'), png)
      await verify(`/${basename(fixturePath)}/sample.png`)
    } finally {
      await rm(fixturePath, { recursive: true })
    }
  }
})

/** HTMLから各配信資産の参照先を抽出するための書式と、不在時の診断。 */
const assetReferences = {
  /** ビルドした画面が参照しているReactのJavaScript。 */
  script: {
    /** HTMLのscript要素から実際の配信パスを取り出す式。 */
    pattern: /<script[^>]+src="(\/assets\/[^"]+)"/,
    /** JavaScriptの参照が見つからない場合の診断。 */
    missingMessage: '画面にReactのJavaScriptの参照がありません'
  },
  /** ビルドした画面のスタイルシート。 */
  stylesheet: {
    /** HTMLのlink要素から実際のCSS配信パスを取り出す式。 */
    pattern: /<link\b(?=[^>]*\brel="stylesheet")[^>]*\bhref="([^"]+)"/,
    /** CSSの参照が見つからない場合の診断。 */
    missingMessage: '画面にCSSの参照がありません'
  }
}

/**
 * 画面のHTMLを取得し、指定された資産の実際の配信URLを返します。
 * @param listeningUrl 公開用サーバーの待ち受けURL。
 * @param asset 画面から参照先を取得する資産の種類。
 * @returns HTMLに指定された資産の実際の配信URL。
 * @throws Error 画面のHTMLに該当する資産の参照がなかった場合。
 */
async function getPageAssetUrl(listeningUrl: string, asset: keyof typeof assetReferences) {
  /** 配信されたHTMLを取得した応答。 */
  const page = await fetch(listeningUrl, { signal: AbortSignal.timeout(3000) })
  /** HTMLの参照先を取り出す書式と不在時の診断。 */
  const { pattern, missingMessage } = assetReferences[asset]
  /** HTMLで指定された資産のパス。 */
  const assetPath = (await page.text()).match(pattern)?.[1]
  if (!assetPath) throw new Error(missingMessage)
  return new URL(assetPath, listeningUrl)
}

/**
 * 空きポートで公開用サーバーを起動し、待受URLと子プロセスを終了する操作を返します。
 * @param apiBaseUrl 公開用サーバーが API 要求を転送するバックエンドのベース URL。
 * @returns 待ち受けを確認済みのサーバーのURLと、その子プロセスの停止操作。
 * @throws Error 待ち受けの確認に失敗した場合。生成したプロセスは停止してから通知します。
 */
async function startListeningServer(apiBaseUrl: string) {
  /** npm start と Docker CMD が使う公開用サーバーのエントリーポイント。 */
  const serverEntry = fileURLToPath(new URL('../../../../src/frontends/typescript/react/server.mjs', import.meta.url))
  /** 中継先と空きポートを環境変数で指定して起動した公開用サーバーのプロセス。 */
  const server = spawn(process.execPath, [serverEntry], {
    env: {
      ...process.env,
      /** 子プロセスの待ち受けポート。0 で空きポートを割り当てる。 */
      PORT: '0',
      /** 公開用サーバーの API 転送先として与えるベース URL。 */
      API_BASE_URL: apiBaseUrl
    },
    stdio: ['ignore', 'pipe', 'pipe'],
    windowsHide: true,
  })
  /** 停止要求後に子プロセスと入出力が実際に閉じるまで待つ通知。 */
  const closed = new Promise<void>(
    /** @param resolve プロセスまたはサーバーの停止完了を知らせる関数。 */
    (resolve) => server.once('close', () => resolve()))
  /**
   * 起動した子プロセスを終了し、closeイベントの完了まで待つ処理。
   * @returns 停止要求後に子プロセスのcloseが通知されるまでの待機処理。
   */
  const close = async () => {
    if (server.pid && server.exitCode === null && server.signalCode === null) {
      server.kill()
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
 * @returns 起動したプロセスが通知したループバックの待ち受けURL。
 * @throws Error 待ち受けURLを確認できず起動が失敗した場合。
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
       * 標準出力または標準エラーから待受URLを確認できた時点で待機を完了します。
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

/**
 * ローカルの中継先と公開用サーバーを起動し、検証後に両方を停止します。
 * @param backend 中継先の代役。
 * @param verify 公開用サーバーを経由して中継を確認する処理。
 * @param protocol 上流との接続に使う通信プロトコル。
 * @returns 中継の検証と両方のサーバーの停止が完了するまでの待機処理。
 * @throws Error 中継先の待ち受けポートが取得できない場合、または検証や起動が失敗した場合。
 */
async function withProxyServer(
  backend: Server,
  verify: (
    /** 公開用サーバーの待ち受けURL。 */
    listeningUrl: string,
    /** 中継先の待ち受けURL。 */
    backendUrl: string
  ) => Promise<void>,
  protocol: 'http:' | 'https:' = 'http:'
) {
  await new Promise<void>(
    /** @param resolve バックエンドの待ち受け開始を知らせる関数。 */
    (resolve) => backend.listen(0, '127.0.0.1', resolve))
  try {
    /** OSが割り当てたバックエンド用ポートを取得するための待受情報。 */
    const backendAddress = backend.address()
    if (!backendAddress || typeof backendAddress === 'string') throw new Error('業務APIのポートを取得できませんでした')
    /** 公開用サーバーに上流の接続先として設定するURL。 */
    const backendUrl = `${protocol}//127.0.0.1:${backendAddress.port}`
    /** 中継先へAPI要求を転送する公開用サーバー。 */
    const server = await startListeningServer(backendUrl)
    try {
      await verify(server.url, backendUrl)
    } finally {
      await server.close()
    }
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
