import { generateKeyPairSync, type KeyObject } from 'node:crypto'
import { constants as HttpStatus } from 'node:http2'
import { afterEach, beforeEach, describe, test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { GoogleIdTokenVerifier } from '../../../../../src/backends/node/infrastructure/authentication/googleIdTokenVerifier.js'
import { createDefaultClaims, createGoogleIdTokenFixture, googleIdTokenDefaults } from '../../test/googleIdTokenFixture.js'

/** この検証器に既知のテスト鍵で、署名済みトークンと対応する公開鍵応答を用意します。 */
const googleTokens = createGoogleIdTokenFixture('test-key')
/** 取得する公開鍵と対応しない署名を用意するための、独立したテスト用鍵の組。 */
const attackerKey = generateKeyPairSync('rsa', {
  /** テスト署名に用いる RSA 鍵の長さ（ビット）。 */
  modulusLength: 2048
})
/**
 * 外部通信なしでテスト用の公開鍵のHTTP応答を取得できる代役。
 * @returns テスト用公開鍵を含むHTTP応答を待機できるPromise。
 */
const publicKeyFetch: typeof fetch = async () => googleTokens.publicKeyResponse()

/** 各テストで新しく作り、検証済みの利用者と認証できない場合の結果を観測する検証器。 */
let tested: GoogleIdTokenVerifier

beforeEach(() => {
  tested = new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, publicKeyFetch)
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(new Date('2026-01-01T00:00:00Z'))
})

afterEach(() => vi.useRealTimers())

test.each(['https://accounts.google.com', 'accounts.google.com'])(
  '発行者が %s の有効なGoogle IDトークンでは、メールアドレスが変わっても同じsubで本人を識別します',
  /** @param issuer ID トークンの発行元として試す iss の値。 */
  async (issuer) => {
    await tested.verify(createToken({ issuer, email: 'before@example.test' })).should.resolves.toStrictEqual(new User('google-user'))
    await tested.verify(createToken({ issuer, email: 'after@example.test' })).should.resolves.toStrictEqual(new User('google-user'))
  },
)

describe('検証時刻を指定するとき', () => {
  test.each([
    ['有効期限の1ミリ秒前に検証すると、本人を識別できます', -1, new User('google-user')],
    ['有効期限に達した時点で検証すると、本人識別子はnullです', 0, null],
    ['有効期限の1ミリ秒後に検証すると、本人識別子はnullです', 1, null],
  ])('Google IDトークンを%s', async (
    /** テスト名に表示するケースの説明。 */
    _,
    /** トークンの有効期限から検証時刻までの差（ミリ秒）。 */
    期限との差,
    /** その時刻でトークンを検証したときに期待する利用者。 */
    利用者
  ) => {
    /** 検証時刻と有効期限の差が指定値であるテスト用資格情報。 */
    const token = arrangeTokenAtExpirationBoundary(期限との差)

    await tested.verify(token).should.resolves.toStrictEqual(利用者)
  })

  /**
   * テスト時計の検証時刻が固定の有効期限から指定された差にある前提を用意します。
   * @param offset 期限から検証時刻までの差（ミリ秒）。
   * @returns 指定された検証時刻に対して有効期限の位置を固定したテスト用資格情報。
   */
  function arrangeTokenAtExpirationBoundary(offset: number) {
    /** 検証時刻との指定差の基準となる有効期限。 */
    const expiresAt = new Date('2026-01-01T01:00:00Z')
    /** 固定の有効期限を持つテスト用資格情報。 */
    const token = createToken({ expiresAt })
    vi.setSystemTime(expiresAt.getTime() + offset)
    return token
  }

  test('公開鍵の有効期間内は再利用し、期限後は再取得してGoogle IDトークンを検証します', async () => {
    /** キャッシュ期間60秒と、同じ条件の検証に使うトークンを用意します。 */
    const { tested, fetchPublicKey, token } = arrangeVerifierWithCachedKey(60)

    await tested.verify(token).should.resolves.toStrictEqual(new User('google-user'))
    await tested.verify(token).should.resolves.toStrictEqual(new User('google-user'))
    fetchPublicKey.should.have.callCount(1)

    vi.setSystemTime(new Date('2026-01-01T00:01:01Z'))
    await tested.verify(token).should.resolves.toStrictEqual(new User('google-user'))
    fetchPublicKey.should.have.callCount(2)
  })

  /**
   * 公開鍵のキャッシュ期間を指定し、その再取得を観測できる検証器を用意します。
   * @param maxAge 公開鍵応答をキャッシュできる秒数。
   * @returns 検証器、取得回数を観測するモック、繰り返し検証に用いるテスト用資格情報。
   */
  function arrangeVerifierWithCachedKey(maxAge: number) {
    /** 指定のキャッシュ期間を返し、取得回数を記録する代役。 */
    const fetchPublicKey = vi.fn<typeof fetch>(async () =>
      googleTokens.publicKeyResponse({ headers: { 'Cache-Control': 'public, max-age=' + maxAge } }),
    )
    return {
      tested: new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, fetchPublicKey),
      fetchPublicKey,
      token: createToken(),
    }
  }
})

test('Google IDトークンのメールアドレスが同じでも、subが異なれば別の利用者として識別します', async () => {
  /** 二つの異なるsubに同じアドレスを持たせ、本人識別に用いる値を区別します。 */
  const email = 'user@example.test'

  await tested.verify(createToken({ email, subject: 'first-user' })).should.resolves.toStrictEqual(new User('first-user'))
  await tested.verify(createToken({ email, subject: 'second-user' })).should.resolves.toStrictEqual(new User('second-user'))
})

test.each([
  ['Googleの公開鍵で署名を検証できないトークン', () => createToken({ signingKey: attackerKey.privateKey })],
  ['発行者がGoogleでないトークン', () => createToken({ issuer: 'https://attacker.example.test' })],
  ['対象のクライアントが異なるトークン', () => createToken({ audience: 'another-client' })],
  ['有効期限が過ぎたトークン', () => createToken({ expiresAt: new Date(Date.now() - 3_600_000) })],
  ['subがないトークン', () => createToken({ subject: null })],
  ['subが空文字列のトークン', () => createToken({ subject: '' })],
  ['subが数値のトークン', () => createToken({ subject: 123 })],
  ['JWT形式でない文字列', () => 'not-a-jwt'],
])('%sを検証すると、本人識別子はnullです', async (
  /** テスト名に表示するケースの説明。 */
  _,
  /** この検証条件の署名済み ID トークンを作る関数。 */
  token
) => {
  await tested.verify(token()).should.resolves.toBe(null)
})

test('Googleの公開鍵取得先がHTTP Unauthorizedを返すと検証処理は公開鍵取得の障害を通知します', async () => {
  /** 公開鍵の取得が指定したHTTP状態で失敗する検証器。 */
  const { tested, fetchPublicKeys } = arrangeVerifierWithKeyFetchFailure(HttpStatus.HTTP_STATUS_UNAUTHORIZED)

  await tested.verify('placeholder').should.rejects.toThrow('Failed to fetch Google public keys.')
  fetchPublicKeys.should.toHaveBeenCalled()
})

/**
 * 指定したHTTP状態で公開鍵の取得に失敗する検証器を用意します。
 * @param status 公開鍵取得の失敗を表すHTTPステータス。
 * @returns 検証器と、その取得要求を観測するモック。
 */
function arrangeVerifierWithKeyFetchFailure(status: number) {
  /** 公開鍵の取得に失敗したことを返す取得処理。 */
  const fetchPublicKeys = vi.fn<typeof fetch>(async () => new Response(null, { status }))
  return { tested: new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, fetchPublicKeys), fetchPublicKeys }
}

/**
 * 指定したクレームと鍵で署名するテスト用トークンを作ります。指定を省くと既定の有効な条件を使います。
 * @param options テストで指定するクレームと署名条件。省略できる値は既定条件を使用します。
 * @returns 検証器へ渡すためのテスト用資格情報。
 */
function createToken({
  subject = googleIdTokenDefaults.subject,
  issuer = googleIdTokenDefaults.issuer,
  audience = googleIdTokenDefaults.clientId,
  email = 'user@example.test',
  expiresAt,
  signingKey,
}: {
  /** 利用者識別子のテスト値。nullでクレームを省いたケースや、数値による型不一致も用意します。 */
  subject?: string | number | null
  /** 検証対象の発行者クレーム。省略時は既定のGoogle発行者を使います。 */
  issuer?: string
  /** トークンの対象クライアントID。異なるアプリ宛てのケースで上書きします。 */
  audience?: string
  /** 本人の識別をsubと区別するために指定できるメールアドレスのテスト値。 */
  email?: string
  /** トークンの有効期限。この時刻をUnix秒にしてexpへ渡します。 */
  expiresAt?: Date
  /** 署名に使うテスト鍵。公開鍵と対応しない署名を試す場合に指定します。 */
  signingKey?: KeyObject
} = {}): string {
  /** 発行・有効期限の基準に使う現在時刻を、クレームの単位に合わせたUnix秒。 */
  const nowSeconds = Math.floor(Date.now() / 1000)
  return googleTokens.createToken({
    ...createDefaultClaims({
      subject,
      nowSeconds,
      expiresAtSeconds: expiresAt ? Math.floor(expiresAt.getTime() / 1000) : undefined,
    }),
    /** トークンの発行元として検証される値。 */
    iss: issuer,
    /** ID トークンの受け手を表すクライアント ID。 */
    aud: audience,
    /** 本人識別子の検証条件に使うメールアドレスのクレーム。 */
    email,
  }, { type: 'JWT', signingKey })
}
