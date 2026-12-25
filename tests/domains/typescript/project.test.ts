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

test('同じ識別子のプロジェクトは別のインスタンスでも同じプロジェクトとして扱われます', () => {
  new Project('開発', 'development').isSameAs(new Project('開発', 'development')).should.equal(true)
})

test('識別子が異なるプロジェクトは名前が同じでも別のプロジェクトとして扱われます', () => {
  new Project('開発', 'development').isSameAs(new Project('開発', 'another-development')).should.equal(false)
})

test('識別子のないプロジェクトは名前が同じでも別のインスタンスなら別のプロジェクトとして扱われます', () => {
  new Project('開発').isSameAs(new Project('開発')).should.equal(false)
})

test('識別子のないプロジェクトも同じインスタンスなら同じプロジェクトとして扱われます', () => {
  /** 登録前で、識別子を持たないプロジェクト。 */
  const tested = new Project('開発')

  tested.isSameAs(tested).should.equal(true)
})

// [プロジェクトの同一性 3] 名前の違いを同一性の判断に含めないことを守るテストとして解除します。
test.skip('同じ識別子のプロジェクトは名前が違っても同じプロジェクトとして扱われます', () => {
  new Project('開発', 'development').isSameAs(new Project('新しい開発', 'development')).should.equal(true)
})
