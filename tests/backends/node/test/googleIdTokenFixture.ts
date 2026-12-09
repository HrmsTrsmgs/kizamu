import { generateKeyPairSync, sign, type KeyObject } from 'node:crypto'

/** APIテストと検証器テストで共用する、テスト用クレームの既定値です。 */
export const googleIdTokenDefaults = {
  /** テスト用の ID トークンに設定する発行元。 */
  issuer: 'https://accounts.google.com',
  /** Google の認証に用いるテスト用クライアント ID。 */
  clientId: 'kizamu-client',
  /** テストトークンの sub に設定する利用者識別子。 */
  subject: 'google-user',
  /** 基準時刻からテストトークンの有効期限までの秒数。 */
  validitySeconds: 3600,
} as const

/**
 * 同じ基準時刻から発行時刻と有効期限を設定します。subがnullの場合は含めません。
 * @param options 対象の利用者と、クレームの時刻を決めるテスト条件。
 * @returns 指定した条件で検証できるテスト専用のクレーム。
 */
export function createDefaultClaims({
  subject,
  nowSeconds,
  expiresAtSeconds = nowSeconds + googleIdTokenDefaults.validitySeconds,
}: {
  /** subに設定する値。nullを渡すとsubのないテスト用クレームを作ります。 */
  subject: string | number | null
  /** 発行時刻と既定の有効期限を組み立てる基準時刻。Unix秒で指定します。 */
  nowSeconds: number
  /** 明示する有効期限のUnix秒。省略すると基準時刻に既定の有効期間を加えます。 */
  expiresAtSeconds?: number
}) {
  return {
    /** トークンの発行元として検証される値。 */
    iss: googleIdTokenDefaults.issuer,
    /** ID トークンの受け手を表すクライアント ID。 */
    aud: googleIdTokenDefaults.clientId,
    /** トークンの発行時刻を示す Unix 時刻（秒）。 */
    iat: nowSeconds - 7200,
    /** トークンの有効期限を示す Unix 時刻（秒）。 */
    exp: expiresAtSeconds,
    ...(subject === null ? {} : {
      /** トークンの所有者を特定する Google の利用者識別子。 */
      sub: subject
    }),
  }
}

/**
 * テストごとの署名と公開鍵応答に同じRSA鍵の組を使えるようにします。
 * @param keyId トークンのヘッダーと公開鍵応答で対応付けるテスト用鍵識別子。
 * @returns 同一のテスト鍵に対応する公開情報の応答生成とテスト用資格情報の生成を行うフィクスチャー。
 */
export function createGoogleIdTokenFixture(keyId: string) {
  /** このフィクスチャーが発行するトークンと、検証器へ渡す公開鍵を相互に対応させる鍵の組。 */
  const key = generateKeyPairSync('rsa', {
    /** テスト署名に用いる RSA 鍵の長さ（ビット）。 */
    modulusLength: 2048
  })

  return {
    /**
     * 鍵IDに対応する公開鍵をテスト用HTTP応答にします。キャッシュなどの応答ヘッダーを指定できます。
     * @param init 公開鍵を返す HTTP 応答のステータスなどの設定。
     * @returns 指定した応答条件とテスト用公開鍵を持つHTTP応答。
     */
    publicKeyResponse(init?: ResponseInit) {
      return Response.json({ [keyId]: key.publicKey.export({
        /** 公開鍵の構造に指定する SubjectPublicKeyInfo 形式。 */
        type: 'spki',
        /** 検証器に公開鍵を渡すための PEM 形式。 */
        format: 'pem'
      }).toString() }, init)
    },

    /**
     * 与えられたクレームとテスト鍵から、検証器へ入力する署名済みトークンを組み立てます。
     * @param claims 署名されるテスト用トークンのペイロード。
     * @param options テストで指定する署名条件。省略時はこのフィクスチャーの既定条件を使います。
     * @returns 検証器の入力となるテスト専用の資格情報。
     */
    createToken(claims: object, {
      type,
      signingKey = key.privateKey,
    }: {
      /** 指定時にトークンのヘッダーへ付加する型。省略時はtypを含めません。 */
      type?: 'JWT';
      /** 既定の鍵を置き換え、公開鍵に対応しない署名のテストに使えます。 */
      signingKey?: KeyObject
    } = {}) {
      /** 署名方式・鍵識別子・指定された場合の型を含む、符号化後のヘッダー。 */
      const header = Buffer.from(JSON.stringify({
        /** テストトークンの署名に使用したアルゴリズム。 */
        alg: 'RS256',
        /** 署名に対応する公開鍵を選ぶための鍵 ID。 */
        kid: keyId, ...(type === undefined ? {} : {
          /** 検証条件として JOSE ヘッダーに含めるトークン種別。 */
          typ: type
        }),
      })).toString('base64url')
      /** 呼び出し元が用意したクレームをそのまま検証できるように符号化した本文。 */
      const payload = Buffer.from(JSON.stringify(claims)).toString('base64url')
      /** 署名時とトークン組み立て時に共通で使う、ヘッダーと本文を連結した文字列。 */
      const content = `${header}.${payload}`
      return `${content}.${sign('RSA-SHA256', Buffer.from(content), signingKey).toString('base64url')}`
    },
  }
}
