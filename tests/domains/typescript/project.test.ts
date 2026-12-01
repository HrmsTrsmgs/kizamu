import { test } from 'vitest'
import { Project } from 'kizamu-domain-typescript'

test('プロジェクトを作成すると指定した名前が設定されます', () => {
  /** 登録前に利用者が入力した名前だけを持つプロジェクト。 */
  const tested = new Project('プロジェクトA')

  tested.name.should.equal('プロジェクトA')
})

test('保存済みプロジェクトを復元すると識別子が保たれます', () => {
  /** 保存済み識別子と画面に表示する名前を異なる値にした復元例。 */
  const tested = new Project('開発', 'development')

  tested.should.have.property('id', 'development')
})
