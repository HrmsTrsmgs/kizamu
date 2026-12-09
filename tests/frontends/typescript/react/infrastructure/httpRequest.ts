/**
 * fetch の1回分の呼び出しから、通信テストで照合する要求の内容を読み取ります。
 * @param request fetch呼び出し時の宛先とオプションを含む引数の組。
 * @returns URL、HTTPメソッド、認証・形式ヘッダー、本文の観測値。
 */
export function readFetchRequest([url, init]: Parameters<typeof fetch>) {
  /** 要求に指定されたヘッダー。 */
  const headers = new Headers(init?.headers)
  return {
    /** API クライアントが要求を送る URL。 */
    url,
    /** 要求で使う HTTP メソッド。未指定の場合は GET。 */
    method: init?.method ?? 'GET',
    /** 要求に付ける Authorization ヘッダーの値。 */
    authorization: headers.get('Authorization'),
    /** 要求本文の形式を示す Content-Type ヘッダーの値。 */
    contentType: headers.get('Content-Type'),
    /** fetch に渡された要求本文。 */
    body: init?.body,
  }
}
