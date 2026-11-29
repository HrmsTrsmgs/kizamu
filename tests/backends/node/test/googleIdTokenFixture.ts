import { generateKeyPairSync, sign, type KeyObject } from 'node:crypto'

/** APIテストと検証器テストで共用する、テスト用クレームの既定値です。 */
export const googleIdTokenDefaults = {
  issuer: 'https://accounts.google.com',
  clientId: 'kizamu-client',
  subject: 'google-user',
  validitySeconds: 3600,
} as const

/** 同じ基準時刻から発行時刻と有効期限を設定します。subがnullの場合は含めません。 */
export function createDefaultClaims({
  subject,
  nowSeconds,
  expiresAtSeconds = nowSeconds + googleIdTokenDefaults.validitySeconds,
}: {
  subject: string | number | null
  nowSeconds: number
  expiresAtSeconds?: number
}) {
  return {
    iss: googleIdTokenDefaults.issuer,
    aud: googleIdTokenDefaults.clientId,
    iat: nowSeconds - 7200,
    exp: expiresAtSeconds,
    ...(subject === null ? {} : { sub: subject }),
  }
}

export function createGoogleIdTokenFixture(keyId: string) {
  const key = generateKeyPairSync('rsa', { modulusLength: 2048 })

  return {
    publicKeyResponse(init?: ResponseInit) {
      return Response.json({ [keyId]: key.publicKey.export({ type: 'spki', format: 'pem' }).toString() }, init)
    },

    createToken(claims: object, {
      type,
      signingKey = key.privateKey,
    }: { type?: 'JWT'; signingKey?: KeyObject } = {}) {
      const header = Buffer.from(JSON.stringify({
        alg: 'RS256', kid: keyId, ...(type === undefined ? {} : { typ: type }),
      })).toString('base64url')
      const payload = Buffer.from(JSON.stringify(claims)).toString('base64url')
      const content = `${header}.${payload}`
      return `${content}.${sign('RSA-SHA256', Buffer.from(content), signingKey).toString('base64url')}`
    },
  }
}
