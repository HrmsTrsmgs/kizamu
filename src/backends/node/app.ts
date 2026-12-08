import Fastify, { type FastifyInstance } from 'fastify'
import type { IdTokenVerifier } from './api/authentication/bearerAuthentication.js'
import { registerHealthEndpoint } from './api/health/healthEndpoint.js'
import { registerProjectEndpoints } from './api/projects/projectEndpoints.js'
import { registerTimeRecordEndpoints } from './api/timeRecords/timeRecordEndpoints.js'
import { ProjectOperationsFactory } from './application/projects/projectOperationsFactory.js'
import { TimeRecordOperationsFactory } from './application/timeRecords/timeRecordOperationsFactory.js'
import { GoogleIdTokenVerifier } from './infrastructure/authentication/googleIdTokenVerifier.js'
import { InMemoryUserProjectRepositoryProvider } from './infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'
import { timeRecordIdProvider } from './infrastructure/timeRecords/timeRecordIdProvider.js'
import { timeProvider } from './infrastructure/timeRecords/timeProvider.js'
import { InMemoryUserTimeRecordRepositoryProvider } from './infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'

/**
 * 認証と利用者別のメモリ保存先を接続し、待ち受け開始前の API サーバーを返します。
 * @param verifier Bearer トークンから利用者を特定する検証器。
 */
export function createApp(verifier: IdTokenVerifier = new GoogleIdTokenVerifier(process.env.GOOGLE_CLIENT_ID ?? '')): FastifyInstance {
  /** この呼び出しで経路を登録するサーバー。 */
  const app = Fastify()
  /** このアプリの寿命を通して利用者ごとの作業記録を保持する保存先。 */
  const repositories = new InMemoryUserTimeRecordRepositoryProvider()
  /** 利用者の保存先に識別子発行と時計を組み合わせて記録を操作するための生成元。 */
  const timeRecords = new TimeRecordOperationsFactory(repositories, timeRecordIdProvider, timeProvider)
  /** このアプリ内で利用者ごとにプロジェクトを登録・取得するための生成元。 */
  const projects = new ProjectOperationsFactory(new InMemoryUserProjectRepositoryProvider())

  registerHealthEndpoint(app)
  registerTimeRecordEndpoints(app, timeRecords, projects, verifier)
  registerProjectEndpoints(app, projects, verifier)
  return app
}
