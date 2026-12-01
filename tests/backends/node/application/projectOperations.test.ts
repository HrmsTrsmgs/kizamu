import { test, vi } from 'vitest'
import { Project } from 'kizamu-domain-typescript'
import { ProjectOperations } from '../../../../src/backends/node/application/projectOperations.js'

test('保存済みのプロジェクトの一覧を取得できます', () => {
  /** 二件を保存済みとして返し、登録名の一覧を確認する保存先。 */
  const repository = 保存先を用意する(new Project('開発'), new Project('調査'))
  /** 保存先から既存のプロジェクトを取得する操作。 */
  const tested = new ProjectOperations(repository)

  tested.getProjects().map(
    /** @param it 一覧から名前を取り出すプロジェクト。 */
    it => it.name).should.have.members(['開発', '調査'])
})

test('登録すると指定された名前のプロジェクトが保存されます', () => {
  /** 新規プロジェクトが一度だけ渡されたかを観測する保存先。 */
  const repository = 保存先を用意する()
  /** 登録時に保存先へ渡すプロジェクトを観測するための操作。 */
  const tested = new ProjectOperations(repository)

  tested.register('開発')

  repository.add.mock.calls.should.toStrictEqual([[new Project('開発')]])
})

test('登録すると指定された名前のプロジェクトが返ります', () => {
  /** 登録結果として呼び出し元に返るプロジェクトを確認する操作。 */
  const tested = new ProjectOperations(保存先を用意する())

  tested.register('開発').should.toStrictEqual(new Project('開発'))
})

/**
 * 一覧に指定したプロジェクトを返し、新しく追加された値を記録する保存先を用意します。
 * @param projects 保存済みとして一覧から返すプロジェクト。
 */
function 保存先を用意する(...projects: Project[]) {
  return {
    /** 保存先への追加要求を記録する代役。 */
    add: vi.fn(),
    /** 保存先から返す一覧を用意する代役。 */
    all: vi.fn().mockReturnValue(projects)
  }
}
