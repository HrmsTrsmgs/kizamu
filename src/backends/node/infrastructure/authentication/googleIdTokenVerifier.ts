import { OAuth2Client } from 'google-auth-library'
import { User } from 'kizamu-domain-typescript'

/** Google IDトークンを検証し、本人を識別します。 */
export class GoogleIdTokenVerifier {
  /** 署名の検証と公開鍵の取得・再利用をこの検証器の寿命に合わせて扱うGoogleクライアント。 */
  readonly #client: OAuth2Client
  /** トークンの対象アプリを照合するWebクライアントID。 */
  readonly #clientId: string

  /**
   * 指定したアプリの利用者を本人確認するための検証器を生成します。
   * @param clientId トークンの受け手として照合する Google クライアント ID。
   * @param publicKeyFetch 署名検証に使う Google の公開鍵を取得する通信関数。
   */
  constructor(clientId: string, publicKeyFetch: typeof fetch = fetch) {
    this.#clientId = clientId
    this.#client = new OAuth2Client({ transporterOptions: { fetchImplementation: publicKeyFetch } })
  }

  /**
   * Google が対象アプリ向けに発行した、有効な署名と有効期限を持つ ID トークンで利用者を特定します。
   * @param idToken 本人確認の対象となる Google ID トークン。
   * @returns sub で識別した利用者。検証失敗、期限切れ、または sub が空文字列や文字列以外の場合は null。
   * @throws {Error} 検証に必要な Google 公開鍵を取得できなかった場合。
   */
  async verify(idToken: string): Promise<User | null> {
    /** 署名の確認に使うGoogleの証明書。取得失敗はトークン不正と区別して呼び出し元に伝えます。 */
    const { certs } = await this.#client.getFederatedSignonCertsAsync().catch((
      /** 公開鍵の取得に失敗した原因。 */
      cause: unknown
    ) => {
      throw new Error('Failed to fetch Google public keys.', { cause })
    })
    try {
      /** 署名・発行者・対象アプリを検証した結果。ここから本人の識別に使うクレームを読みます。 */
      const ticket = await this.#client.verifySignedJwtWithCertsAsync(
        idToken, certs, this.#clientId, ['https://accounts.google.com', 'accounts.google.com'],
      )
      /** 有効期限と利用者識別子を照合する検証済みのクレーム。 */
      const payload = ticket.getPayload()
      if (!payload || Date.now() >= payload.exp * 1000) return null

      /** 利用者の同一性を表すGoogleのsub。空でない文字列の場合に採用します。 */
      const subject = payload.sub
      return typeof subject === 'string' && subject.length > 0 ? new User(subject) : null
    } catch {
      return null
    }
  }
}
