import { mkdtemp, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { existsSync } from 'node:fs'
import { describe, onTestFinished, test } from 'vitest'
import { LazySqliteDataSource } from '../../../../../src/backends/node/infrastructure/sqlite/lazySqliteDataSource.js'

describe('LazySqliteDataSource', () => {
  test('生成しただけではSQLiteファイルを作らない', async () => {
    const { databasePath } = await ArrangeFor生成しただけではSQLiteファイルを作らない()

    existsSync(databasePath).should.toBe(false)
  })

  /** 生成だけを行った保存先を用意します。 */
  async function ArrangeFor生成しただけではSQLiteファイルを作らない() {
    const databasePath = await ArrangeDatabasePath()
    const tested = new LazySqliteDataSource(databasePath, [])
    onTestFinished(() => tested[Symbol.asyncDispose]())
    return { databasePath }
  }

  test('取得すると初期化済みの接続を返し、SQLiteファイルを作る', async () => {
    const { tested, databasePath } = await ArrangeFor取得すると初期化済みの接続を返しSQLiteファイルを作る()

    const database = await tested.get()

    database.isInitialized.should.toBe(true)
    existsSync(databasePath).should.toBe(true)
  })

  /** 未取得の保存先とその保存先ファイルの場所を用意します。 */
  async function ArrangeFor取得すると初期化済みの接続を返しSQLiteファイルを作る() {
    const databasePath = await ArrangeDatabasePath()
    const tested = new LazySqliteDataSource(databasePath, [])
    onTestFinished(() => tested[Symbol.asyncDispose]())
    return { tested, databasePath }
  }

  test('複数回取得しても同じ接続を返す', async () => {
    const { tested, 最初に取得した接続 } = await ArrangeFor複数回取得しても同じ接続を返す()

    await tested.get().should.resolves.toBe(最初に取得した接続)
  })

  /** 一度取得した保存先と、そのとき返った接続を用意します。 */
  async function ArrangeFor複数回取得しても同じ接続を返す() {
    const tested = ArrangeTested()
    return { tested, 最初に取得した接続: await tested.get() }
  }

  test('破棄すると取得済みの接続を閉じる', async () => {
    const { tested, database } = await ArrangeFor破棄すると取得済みの接続を閉じる()

    await tested[Symbol.asyncDispose]()

    database.isInitialized.should.toBe(false)
  })

  /** 一度取得した保存先と、そのとき返った接続を用意します。 */
  async function ArrangeFor破棄すると取得済みの接続を閉じる() {
    const tested = ArrangeTested()
    return { tested, database: await tested.get() }
  }

  test('取得していない保存先の破棄は何もせず完了する', async () => {
    const tested = ArrangeTested()

    await tested[Symbol.asyncDispose]().should.resolves.toBeUndefined()
  })

  /** テスト終了時に破棄するインメモリの保存先を用意します。 */
  function ArrangeTested() {
    const tested = new LazySqliteDataSource(':memory:', [])
    onTestFinished(() => tested[Symbol.asyncDispose]())
    return tested
  }

  /** テスト終了時に削除する一時フォルダー内のSQLiteファイルの場所を用意します。 */
  async function ArrangeDatabasePath() {
    const directory = await mkdtemp(join(tmpdir(), 'lazy-sqlite-'))
    onTestFinished(() => rm(directory, { recursive: true, force: true }))
    return join(directory, 'test.sqlite')
  }
})
