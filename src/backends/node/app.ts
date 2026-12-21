import Fastify, { type FastifyInstance } from 'fastify'
import type { IdTokenVerifier } from './api/authentication/bearerAuthentication.js'
import { registerHealthEndpoint } from './api/health/healthEndpoint.js'
import { registerProjectEndpoints } from './api/projects/projectEndpoints.js'
import { registerTimeRecordEndpoints } from './api/timeRecords/timeRecordEndpoints.js'
import { ProjectOperationsFactory } from './application/projects/projectOperationsFactory.js'
import { TimeRecordOperationsFactory } from './application/timeRecords/timeRecordOperationsFactory.js'
import { GoogleIdTokenVerifier } from './infrastructure/authentication/googleIdTokenVerifier.js'
import { DatabaseProjectRepository } from './infrastructure/projects/databaseProjectRepository.js'
import { DatabaseUserProjectRepositoryProvider } from './infrastructure/projects/databaseUserProjectRepositoryProvider.js'
import { InMemoryUserProjectRepositoryProvider } from './infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'
import { DatabaseTimeRecordRepository } from './infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { DatabaseUserTimeRecordRepositoryProvider } from './infrastructure/timeRecords/databaseUserTimeRecordRepositoryProvider.js'
import { timeRecordIdProvider } from './infrastructure/timeRecords/timeRecordIdProvider.js'
import { timeProvider } from './infrastructure/timeRecords/timeProvider.js'
import { InMemoryUserTimeRecordRepositoryProvider } from './infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'

/**
 * 認証と利用者別の保存先を接続し、待ち受け開始前の API サーバーを返します。
 * @param verifier Bearer トークンから利用者を特定する検証器。省略時は設定された Google クライアント ID に対応する検証器を使います。
 * @param databasePath 作業記録とプロジェクトを保存するSQLiteファイルの場所。省略時はKIZAMU_DATABASE_PATHを使い、未設定ならメモリに保存します。
 * 指定した場合、SQLite接続は返したサーバーを閉じるときに解放します。
 * @returns 呼び出し側が待ち受けを開始し、利用後に閉じるサーバー。
 */
export function createApp(verifier: IdTokenVerifier = new GoogleIdTokenVerifier(process.env.GOOGLE_CLIENT_ID ?? ''), databasePath: string | undefined = process.env.KIZAMU_DATABASE_PATH): FastifyInstance {
  /** この呼び出しで経路を登録するサーバー。 */
  const app = Fastify()
  /** 保存先を指定した場合だけ作る、作業記録のSQLiteへの接続。 */
  const timeRecordDatabase = databasePath === undefined ? undefined : new DatabaseTimeRecordRepository(databasePath)
  /** 保存先を指定した場合だけ作る、プロジェクトのSQLiteへの接続。 */
  const projectDatabase = databasePath === undefined ? undefined : new DatabaseProjectRepository(databasePath)
  if (timeRecordDatabase !== undefined) app.addHook('onClose', () => timeRecordDatabase[Symbol.asyncDispose]())
  if (projectDatabase !== undefined) app.addHook('onClose', () => projectDatabase[Symbol.asyncDispose]())
  /** このアプリの寿命を通して利用者ごとの作業記録を保持する保存先。 */
  const repositories = timeRecordDatabase === undefined
    ? new InMemoryUserTimeRecordRepositoryProvider()
    : new DatabaseUserTimeRecordRepositoryProvider(timeRecordDatabase)
  /** 利用者の保存先に識別子発行と時計を組み合わせて記録を操作するための生成元。 */
  const timeRecords = new TimeRecordOperationsFactory(repositories, timeRecordIdProvider, timeProvider)
  /** このアプリ内で利用者ごとにプロジェクトを登録・取得するための生成元。 */
  const projects = new ProjectOperationsFactory(projectDatabase === undefined
    ? new InMemoryUserProjectRepositoryProvider()
    : new DatabaseUserProjectRepositoryProvider(projectDatabase))

  registerHealthEndpoint(app)
  registerTimeRecordEndpoints(app, timeRecords, projects, verifier)
  registerProjectEndpoints(app, projects, verifier)
  return app
}
