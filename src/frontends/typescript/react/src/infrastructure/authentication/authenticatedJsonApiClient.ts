import { AuthenticationRequiredError } from '../../presentation/authentication/authenticationRequiredError'

/** 通常の通信失敗と区別して再ログインを要求する HTTP ステータス。 */
const unauthorizedStatus = 401

/**
 * 指定した認証情報で API を要求し、成功応答の内容を取得します。
 * @param path 呼び出す API のパス。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @param options HTTP メソッド・本文・追加ヘッダーなどの要求設定。Authorization ヘッダーには指定のトークンが優先されます。
 * @returns 成功応答の JSON を読み取った値。204 応答では undefined を返します。通信や JSON の読み取りに失敗した場合は Promise が拒否されます。
 * @throws {AuthenticationRequiredError} サーバーが HTTP 401 を返した場合。
 * @throws {Error} サーバーが 401 以外の失敗ステータスを返した場合。
 */
export async function requestAuthenticatedJson(path: string, token: string, options: RequestInit = {}): Promise<unknown> {
  /** 要求固有のヘッダーをコピーし、このログインのトークンを設定する送信用ヘッダー。 */
  const headers = new Headers(options.headers)
  headers.set('Authorization', `Bearer ${token}`)
  /** 再認証・その他の失敗・成功を判別するための HTTP 応答。 */
  const response = await fetch(path, { ...options, headers })
  if (response.status === unauthorizedStatus) {
    throw new AuthenticationRequiredError()
  }
  if (!response.ok) {
    throw new Error()
  }
  if (response.status === 204) return undefined
  return response.json()
}
