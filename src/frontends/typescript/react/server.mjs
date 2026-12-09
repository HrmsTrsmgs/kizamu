import { createServer, request as httpRequest } from 'node:http'
import { constants as HttpStatus } from 'node:http2'
import { request as httpsRequest } from 'node:https'
import { fileURLToPath } from 'node:url'
import serveHandler from 'serve-handler'

/** 同一オリジンで受け付けた業務API要求の中継先。 */
const apiBaseUrl = new URL(process.env.API_BASE_URL)
/** ブラウザーへ配信するビルド済み静的ファイルのディレクトリ。 */
const distPath = fileURLToPath(new URL('./dist/', import.meta.url))
/** 静的ファイルの配信と業務APIへの中継を一つのオリジンで提供するHTTPサーバー。 */
const server = createServer(async (
  /** ブラウザーから同じオリジンに届いた要求。 */
  request,
  /** 静的ファイルまたは中継結果を返す応答。 */
  response
) => {
  if (!request.url?.startsWith('/api/')) {
    await serveHandler(request, response, { public: distPath, directoryListing: false, cleanUrls: false, rewrites: [{ source: '/', destination: '/index.html' }] })
    return
  }

  forwardApiRequest(request, response)
})

/**
 * 業務APIへの要求を中継し、その応答をクライアントに返します。上流との通信に失敗した場合は HTTP 502 を返します。中継の完了を待たずに呼び出し元へ戻ります。
 * @param {import('node:http').IncomingMessage} request /api/ への要求。
 * @param {import('node:http').ServerResponse} response 中継結果を返す応答。
 */
function forwardApiRequest(request, response) {
  /** 受信したパスとクエリを維持した上流APIへの要求先。 */
  const target = new URL(request.url, apiBaseUrl)
  /** 上流のURLに合わせてHTTPまたはHTTPSの要求を開始する処理。 */
  const sendRequest = target.protocol === 'https:' ? httpsRequest : httpRequest
  /** 中継先に送る要求。本文もストリームのまま渡します。 */
  const upstream = sendRequest(target, { method: request.method, headers: { ...request.headers, host: target.host } }, /** @param upstreamResponse 中継先から受け取ったステータス・ヘッダー・本文を持つ応答。 */ upstreamResponse => {
    response.writeHead(upstreamResponse.statusCode, upstreamResponse.headers)
    upstreamResponse.pipe(response)
  })
  upstream.on('error', () => response.writeHead(HttpStatus.HTTP_STATUS_BAD_GATEWAY).end())
  request.pipe(upstream)
}

server.listen(Number(process.env.PORT ?? 3000), () => {
  console.log(`http://localhost:${server.address().port}`)
})
