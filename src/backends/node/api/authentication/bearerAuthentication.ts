import type { User } from 'kizamu-domain-typescript'

/** 提示された ID トークンから利用者を特定する検証器。 */
export interface IdTokenVerifier {
  /**
   * 本人を確認できればその利用者を、不正なトークンなら null を返します。
   * @param idToken 本人確認の対象となる Google ID トークン。
   */
  verify(idToken: string): Promise<User | null>
}

/**
 * Bearer の方式名は大文字と小文字を区別せず照合し、トークンは受け取った表記のまま検証します。
 * @param authorization 要求の Authorization ヘッダー。省略された場合は undefined。
 * @param verifier Bearer トークンから利用者を特定する検証器。
 * @returns 認証した利用者。Bearer 資格情報がない場合や検証器が本人を識別できない場合は null。
 */
export async function getAuthenticatedUser(authorization: string | undefined, verifier: IdTokenVerifier): Promise<User | null> {
  /** 方式名だけを小文字で照合し、後続のトークンは提示された表記のまま渡すための接頭辞。 */
  const prefix = 'bearer '
  if (authorization?.slice(0, prefix.length).toLowerCase() !== prefix) return null
  return verifier.verify(authorization.slice(prefix.length))
}
