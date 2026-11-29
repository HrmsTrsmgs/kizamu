import { generateKeyPairSync, type KeyObject } from 'node:crypto'
import { constants as HttpStatus } from 'node:http2'
import { afterEach, beforeEach, describe, test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { GoogleIdTokenVerifier } from '../../../../../src/backends/node/infrastructure/authentication/googleIdTokenVerifier.js'
import { createDefaultClaims, createGoogleIdTokenFixture, googleIdTokenDefaults } from '../../test/googleIdTokenFixture.js'

const googleTokens = createGoogleIdTokenFixture('test-key')
const attackerKey = generateKeyPairSync('rsa', { modulusLength: 2048 })
// 外部通信だけを差し替え、JWTの検証は実際の検証器へ渡します。
const publicKeyFetch: typeof fetch = async () => googleTokens.publicKeyResponse()

let tested: GoogleIdTokenVerifier

beforeEach(() => {
  tested = new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, publicKeyFetch)
})

test.each(['https://accounts.google.com', 'accounts.google.com'])(
  '発行者が %s の有効なGoogle IDトークンでは、メールアドレスが変わっても同じsubで本人を識別します',
  async (issuer) => {
    await tested.verify(createToken({ issuer, email: 'before@example.test' })).should.resolves.toStrictEqual(new User('google-user'))
    await tested.verify(createToken({ issuer, email: 'after@example.test' })).should.resolves.toStrictEqual(new User('google-user'))
  },
)

describe('検証時刻を指定するとき', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(new Date('2026-01-01T00:00:00Z'))
  })

  afterEach(() => vi.useRealTimers())

  test.each([
    ['有効期限の1ミリ秒前に検証すると、本人を識別できます', -1, new User('google-user')],
    ['有効期限に達した時点で検証すると、本人識別子はnullです', 0, null],
    ['有効期限の1ミリ秒後に検証すると、本人識別子はnullです', 1, null],
  ])('Google IDトークンを%s', async (_, 期限との差, 利用者) => {
    const 有効期限 = new Date('2026-01-01T01:00:00Z')
    const token = createToken({ expiresAt: 有効期限 })

    vi.setSystemTime(有効期限.getTime() + 期限との差)

    await tested.verify(token).should.resolves.toStrictEqual(利用者)
  })

  test('公開鍵の有効期間内は再利用し、期限後は再取得してGoogle IDトークンを検証します', async () => {
    const fetchPublicKey = vi.fn<typeof fetch>(async () =>
      googleTokens.publicKeyResponse({ headers: { 'Cache-Control': 'public, max-age=60' } }),
    )
    const tested = new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, fetchPublicKey)
    const token = createToken()

    await tested.verify(token).should.resolves.toStrictEqual(new User('google-user'))
    await tested.verify(token).should.resolves.toStrictEqual(new User('google-user'))
    fetchPublicKey.should.have.callCount(1)

    vi.setSystemTime(new Date('2026-01-01T00:01:01Z'))
    await tested.verify(token).should.resolves.toStrictEqual(new User('google-user'))
    fetchPublicKey.should.have.callCount(2)
  })
})

test('Google IDトークンのメールアドレスが同じでも、subが異なれば別の利用者として識別します', async () => {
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
])('%sを検証すると、本人識別子はnullです', async (_, token) => {
  await tested.verify(token()).should.resolves.toBe(null)
})

test('Googleの公開鍵取得先がHTTP Unauthorizedを返すと検証処理は公開鍵取得の障害を通知します', async () => {
  const fetchPublicKeys = vi.fn<typeof fetch>(async () => new Response(null, { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))
  const tested = new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, fetchPublicKeys)

  await tested.verify('placeholder').should.rejects.toThrow('Failed to fetch Google public keys.')
  fetchPublicKeys.should.toHaveBeenCalled()
})

function createToken({
  subject = googleIdTokenDefaults.subject,
  issuer = googleIdTokenDefaults.issuer,
  audience = googleIdTokenDefaults.clientId,
  email = 'user@example.test',
  expiresAt,
  signingKey,
}: {
  subject?: string | number | null
  issuer?: string
  audience?: string
  email?: string
  expiresAt?: Date
  signingKey?: KeyObject
} = {}): string {
  const nowSeconds = Math.floor(Date.now() / 1000)
  return googleTokens.createToken({
    ...createDefaultClaims({
      subject,
      nowSeconds,
      expiresAtSeconds: expiresAt ? Math.floor(expiresAt.getTime() / 1000) : undefined,
    }),
    iss: issuer, aud: audience, email,
  }, { type: 'JWT', signingKey })
}
