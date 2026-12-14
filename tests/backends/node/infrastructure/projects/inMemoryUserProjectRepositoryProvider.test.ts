import { beforeEach, describe, test } from 'vitest'
import { Project, User } from 'kizamu-domain-typescript'
import { InMemoryUserProjectRepositoryProvider } from '../../../../../src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'

/** 保存先を照合する本人。同じ識別子の別インスタンスの作成にも使います。 */
const 本人 = new User('first-user')
/** 本人の保存内容から隔離する別の利用者。 */
const 別の利用者 = new User('second-user')
/** 本人が登録する既定のプロジェクト。 */
let 開発: Project
/** 別の登録と区別するプロジェクト。 */
let 調査: Project
/** 各ケースで空の状態から利用者別の保存先を割り当てるプロバイダー。 */
let tested: InMemoryUserProjectRepositoryProvider

beforeEach(() => {
  tested = new InMemoryUserProjectRepositoryProvider()
  開発 = new Project('開発', 'development')
  調査 = new Project('調査', 'research')
})

test('同じ識別子の利用者には同じ保存先が提供されます', () => {
  tested.for(本人).should.equal(tested.for(new User(本人.id)))
})

test('別の利用者には異なる保存先が提供されます', () => {
  tested.for(本人).should.not.equal(tested.for(別の利用者))
})

test('初めて取得した保存先にはプロジェクトがありません', async () => {
  await tested.for(本人).all().should.resolves.toStrictEqual([])
})

test('プロジェクトは登録した順に一覧に並びます', async () => {
  await tested.for(本人).add(調査)
  await tested.for(本人).add(開発)

  await tested.for(本人).all().should.resolves.toStrictEqual([調査, 開発])
})

describe('本人のプロジェクトを保存したとき', () => {
  beforeEach(async () => {
    await arrangeSavedProjects(本人, 開発)
  })

  test('同じ識別子の別の利用者インスタンスでも保存済みプロジェクトを取得できます', async () => {
    await tested.for(new User(本人.id)).all().should.resolves.toStrictEqual([開発])
  })

  test('それぞれの保存先から本人のプロジェクトだけを取得できます', async () => {
    await arrangeSavedProjects(別の利用者, 調査)

    await tested.for(本人).all().should.resolves.toStrictEqual([開発])
    await tested.for(別の利用者).all().should.resolves.toStrictEqual([調査])
  })

  test('一覧の取得後にプロジェクトを追加しても取得済み一覧は変わりません', async () => {
    /** 一件だけ登録済みの時点で取得した一覧。 */
    const 一覧 = await tested.for(本人).all()

    await tested.for(本人).add(調査)

    一覧.should.toStrictEqual([開発])
    await tested.for(本人).all().should.resolves.toStrictEqual([開発, 調査])
  })

  test('同じ利用者でも別のプロバイダーの保存先には元のプロジェクトが入りません', async () => {
    await new InMemoryUserProjectRepositoryProvider().for(本人).all().should.resolves.toStrictEqual([])
  })
})

/**
 * 指定した利用者の保存先にプロジェクトを追加しておきます。
 * @param user プロジェクトを所有する利用者。
 * @param project 本人の保存先に加えるプロジェクト。
 */
async function arrangeSavedProjects(user: User, project: Project) {
  await tested.for(user).add(project)
}
