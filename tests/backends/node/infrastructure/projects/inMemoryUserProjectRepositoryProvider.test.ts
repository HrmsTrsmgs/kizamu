import { beforeEach, test } from 'vitest'
import { Project, User } from 'kizamu-domain-typescript'
import { InMemoryUserProjectRepositoryProvider } from '../../../../../src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'

/** 保存先を照合する本人。同じ識別子の別インスタンスの作成にも使います。 */
const 本人 = new User('first-user')
/** 本人の保存内容から隔離する別の利用者。 */
const 別の利用者 = new User('second-user')
/** 各ケースで空の状態から利用者別の保存先を割り当てるプロバイダー。 */
let tested: InMemoryUserProjectRepositoryProvider

beforeEach(() => {
  tested = new InMemoryUserProjectRepositoryProvider()
})

test('同じ識別子の利用者には同じ保存先が提供されます', () => {
  tested.for(本人).should.equal(tested.for(new User(本人.id)))
})

test('別の利用者には異なる保存先が提供されます', () => {
  tested.for(本人).should.not.equal(tested.for(別の利用者))
})

test('初めて取得した保存先にはプロジェクトがありません', () => {
  tested.for(本人).all().should.toStrictEqual([])
})

test('同じ識別子の別の利用者インスタンスでも保存済みプロジェクトを取得できます', () => {
  /** 本人の保存先に一度だけ登録するプロジェクト。 */
  const project = new Project('開発', 'development')
  tested.for(本人).add(project)

  tested.for(new User(本人.id)).all().should.toStrictEqual([project])
})

test('それぞれの保存先から本人のプロジェクトだけを取得できます', () => {
  /** 一人目に登録するプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  /** 二人目に登録する別のプロジェクト。 */
  const 調査 = new Project('調査', 'research')
  tested.for(本人).add(開発)
  tested.for(別の利用者).add(調査)

  tested.for(本人).all().should.toStrictEqual([開発])
  tested.for(別の利用者).all().should.toStrictEqual([調査])
})

test('プロジェクトは登録した順に一覧に並びます', () => {
  /** 二番目とは名前も識別子も異なる、一番目に登録するプロジェクト。 */
  const 調査 = new Project('調査', 'research')
  /** 最初に登録したものより後に一覧へ追加するプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  tested.for(本人).add(調査)
  tested.for(本人).add(開発)

  tested.for(本人).all().should.toStrictEqual([調査, 開発])
})

test('一覧の取得後にプロジェクトを追加しても取得済み一覧は変わりません', () => {
  /** 本人の保存先に先に登録するプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  /** 後で追加し、次の一覧だけに含まれるプロジェクト。 */
  const 調査 = new Project('調査', 'research')
  tested.for(本人).add(開発)
  /** 一件だけ登録済みの時点で取得した一覧。 */
  const 一覧 = tested.for(本人).all()

  tested.for(本人).add(調査)

  一覧.should.toStrictEqual([開発])
  tested.for(本人).all().should.toStrictEqual([開発, 調査])
})

test('同じ利用者でも別のプロバイダーの保存先には元のプロジェクトが入りません', () => {
  tested.for(本人).add(new Project('開発', 'development'))

  new InMemoryUserProjectRepositoryProvider().for(本人).all().should.toStrictEqual([])
})
