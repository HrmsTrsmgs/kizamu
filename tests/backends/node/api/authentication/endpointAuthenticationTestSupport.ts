import { User } from 'kizamu-domain-typescript'
import { vi } from 'vitest'
import type { IdTokenVerifier } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'

/** 更新元を同一オリジンと認めないSec-Fetch-Siteの値。ヘッダー省略も含みます。 */
export const 同一オリジンを示さないヘッダー値 = ['same-site', 'cross-site', 'none', 'unknown', undefined]

/** 呼び出し側が利用者を省略したとき、要求と保存先で共用するテスト用識別子。 */
export const defaultUser = 'test-user'

/**
 * 検証器に渡すテスト専用の識別値をBearer資格情報にします。
 * @param user 検証器が利用者の識別子として扱う値。省略すると共通の利用者を使います。
 * @returns Authorizationヘッダーに設定するBearer形式の値。
 */
export function authorization(user = defaultUser) {
  return 'Bearer ' + user
}

/**
 * 既定では受け取ったテスト用トークンを利用者の識別子にする検証器を用意します。
 * @returns 呼び出しの観測と認証結果の差し替えができる検証関数。
 */
export function createTokenVerifierMock() {
  return vi.fn<IdTokenVerifier['verify']>(
    /** @param token 代役の検証器が利用者の識別子として受け取るトークン。 */
    async token => new User(token))
}

/**
 * 検証器が本人を特定できない状態にします。
 * @param verifyToken 認証結果を差し替える本人確認の代役。
 */
export function arrangeUnidentifiedUser(verifyToken: ReturnType<typeof createTokenVerifierMock>) {
  verifyToken.mockResolvedValue(null)
}

/**
 * 次の認証要求だけで本人を特定できないようにします。
 * @param verifyToken 次の認証結果を差し替える本人確認の代役。
 */
export function arrangeNextUnidentifiedUser(verifyToken: ReturnType<typeof createTokenVerifierMock>) {
  verifyToken.mockResolvedValueOnce(null)
}
