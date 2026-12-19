import { constants as HttpStatus } from 'node:http2'
import type { FastifyReply } from 'fastify'
import type { User } from 'kizamu-domain-typescript'
import { getAuthenticatedUser, type IdTokenVerifier } from './bearerAuthentication.js'

/**
 * Bearer 資格情報で本人を特定して処理を実行し、特定できなければ HTTP 401 を返します。
 * @template TResult 本人確認が成功したときに各操作から返す結果の型。
 * @param authorization 要求の Authorization ヘッダー。省略された場合は undefined。
 * @param reply HTTP 401 の応答を返すための Fastify の応答。
 * @param verifier Bearer トークンから利用者を特定する検証器。
 * @param operation 本人確認が成功した後、その利用者に対して実行する処理。
 * @returns 認証後の操作結果、または認証失敗応答の送信完了を待つ Promise。
 * @throws 検証処理や本人確認後の操作が失敗した場合、元の例外で Promise が拒否されます。
 */
export async function withAuthenticatedUser<TResult>(
  authorization: string | undefined,
  reply: FastifyReply,
  verifier: IdTokenVerifier,
  operation: (/** 確認済みの利用者。 */ user: User) => TResult,
) {
  /** 操作対象を決める、資格情報から特定した利用者。 */
  const user = await getAuthenticatedUser(authorization, verifier)
  if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
  return operation(user)
}
