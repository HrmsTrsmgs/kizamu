import type { User } from '../../application/user.js'

export interface IdTokenVerifier {
  verify(idToken: string): Promise<User | null>
}

/** Bearer資格情報から認証済みの利用者を取得します。 */
export async function getAuthenticatedUser(authorization: string | undefined, verifier: IdTokenVerifier): Promise<User | null> {
  const prefix = 'bearer '
  if (authorization?.slice(0, prefix.length).toLowerCase() !== prefix) return null
  return verifier.verify(authorization.slice(prefix.length))
}
