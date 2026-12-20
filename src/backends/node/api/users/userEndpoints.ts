import type { FastifyInstance } from 'fastify'
import type { ProjectOperationsFactory } from '../../application/projects/projectOperationsFactory.js'
import type { IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { withAuthenticatedUser } from '../authentication/withAuthenticatedUser.js'
import { requireSameOrigin } from '../authentication/sameOrigin.js'
import { toProjectResponse } from '../projects/projectResponse.js'

/**
 * 認証した利用者の本人情報を返す経路を設定します。同一オリジンの要求を受け付けます。
 * @param app エンドポイントを登録する Fastify インスタンス。
 * @param projects 認証した利用者に対応するプロジェクト操作を取得するファクトリー。
 * @param verifier Bearer トークンから利用者を特定する検証器。
 */
export function registerUserEndpoints(app: FastifyInstance, projects: ProjectOperationsFactory, verifier: IdTokenVerifier): void {
  app.get('/api/me', { preHandler: requireSameOrigin }, async (
    /** 認証ヘッダーを読み取る要求。 */
    request,
    /** 認証の成否に応じたステータスと結果を返す Fastify の応答。 */
    reply
  ) =>
    withAuthenticatedUser(request.headers.authorization, reply, verifier,
      /** @param user プロジェクトの取得先を決める認証済みの利用者。 */
      user => reply.send({ projects: projects.for(user).getProjects().map(toProjectResponse) })),
  )
}
