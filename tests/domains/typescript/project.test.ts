import { beforeEach, describe, test } from 'vitest'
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

// 06-アーカイブ-02 アーカイブ状態は未実装です。作成直後の状態を確認するRedで解除します。
test.skip('作成した直後のプロジェクトはアーカイブされていません', () => {
  new Project('開発').should.have.property('isArchived', false)
})

describe('保存済みのプロジェクト', () => {
  /** アーカイブ前の識別子と名前を持つプロジェクト。 */
  let tested: Project

  beforeEach(() => {
    tested = new Project('開発', 'development')
  })

  // 06-アーカイブ-04 アーカイブ操作は未実装です。保存済みプロジェクトの状態遷移を確認するRedで解除します。
  test.skip('保存済みのプロジェクトをアーカイブするとアーカイブ済みになります', () => {
    tested.isArchived.should.equal(false)

    tested.archive().isArchived.should.equal(true)
  })

  // 06-アーカイブ-06 アーカイブ操作は未実装です。識別子と名前の維持を確認するRedで解除します。
  test.skip('保存済みのプロジェクトをアーカイブしても識別子と名前を維持します', () => {
    const アーカイブ後 = tested.archive()

    アーカイブ後.should.have.property('id', 'development')
    アーカイブ後.name.should.equal('開発')
  })
})
