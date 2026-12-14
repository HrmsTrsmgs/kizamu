import { beforeEach, describe, test } from 'vitest'
import { Project } from 'kizamu-domain-typescript'
import { ProjectOperations } from '../../../../../src/backends/node/application/projects/projectOperations.js'
import { createProjectRepositoryMock } from '../../test/createProjectRepositoryMock.js'

describe('ProjectOperations', () => {
  /** ケースごとに一覧応答と追加・置き換え要求を観測する保存先。 */
  let repository: ReturnType<typeof createProjectRepositoryMock>
  /** ケースの登録・一覧取得・名前変更を扱う操作。 */
  let tested: ProjectOperations
  /** 保存済みのプロジェクトの一覧に含めるプロジェクト。 */
  let 開発: Project
  /** 開発とは別に一覧に含めるプロジェクト。 */
  let 調査: Project

  beforeEach(() => {
    開発 = new Project('開発')
    調査 = new Project('調査')
    repository = createProjectRepositoryMock()
    arrangeRepositoryKeepingRegisteredProjects()
    tested = new ProjectOperations(repository)
  })

  test('保存済みのプロジェクトの一覧を取得できます', () => {
    arrangeListedProjects(開発, 調査)

    tested.getProjects().map(
      /** @param it 一覧から名前を取り出すプロジェクト。 */
      it => it.name).should.have.members(['開発', '調査'])
  })

  /**
   * 指定したプロジェクトが保存済み一覧として取得できる前提を用意します。
   * @param projects 一覧取得で保存済みとして返すプロジェクト。
   */
  function arrangeListedProjects(...projects: Project[]) {
    repository.all.mockReturnValue(projects)
  }

  test('登録すると指定された名前のプロジェクトが保存されます', () => {
    tested.register('開発')

    repository.add.mock.calls.map(([project]) => project.name).should.toStrictEqual(['開発'])
  })

  test('登録すると指定された名前のプロジェクトが返ります', () => {
    tested.register('開発').name.should.equal('開発')
  })

  test('登録したプロジェクトは一覧でも同じ識別子を返します', () => {
    /** 一覧と照合する識別子を含む登録結果。 */
    const 登録結果 = tested.register('開発')

    /** 登録済みの識別子を確認する一覧。 */
    const 一覧 = tested.getProjects()

    登録結果.should.have.property('id').that.is.a('string').and.matches(/\S/)
    一覧.map(
      /** @param it 一覧から識別子を取り出すプロジェクト。 */
      it => it.id).should.deep.equal([登録結果.id])
  })

  test('異なる二つのプロジェクトを登録すると別々の識別子を返します', () => {
    /** 一件目に発行された識別子を持つプロジェクト。 */
    const 開発 = tested.register('開発')

    /** 一件目と異なる識別子を持つことを確かめる二件目の結果。 */
    const 調査 = tested.register('調査')

    開発.should.have.property('id').that.is.a('string').and.matches(/\S/)
    調査.should.have.property('id').that.is.a('string').and.matches(/\S/).and.not.equal(開発.id)
  })

  // 06-業務-03 名前変更時の置き換え要求は未検証です。指定した識別子と新しい名前で一度だけ要求し成功を返すことを確認するRedで解除します。
  test.skip('指定した識別子と新しい名前で一度だけ置き換えを要求し成功を返します', () => {
    arrangeFor指定した識別子と新しい名前で一度だけ置き換えを要求し成功を返します()

    tested.rename('development', '製品開発').should.equal(true)

    repository.replace.should.toHaveBeenCalledExactlyOnceWith(new Project('製品開発', 'development'))
  })

  /** 保存先がプロジェクトの置き換えに成功するようにします。 */
  function arrangeFor指定した識別子と新しい名前で一度だけ置き換えを要求し成功を返します() {
    repository.replace.mockReturnValue(true)
  }

  // 06-業務-04 保存先が置き換えに失敗した場合の戻り値は未検証です。名前変更が失敗を返すことを確認するRedで解除します。
  test.skip('保存先が置き換えに失敗すると名前変更は失敗を返します', () => {
    tested.rename('development', '製品開発').should.equal(false)
  })

  /** 登録したプロジェクトを記憶し、後の一覧取得で追加順に返します。 */
  function arrangeRepositoryKeepingRegisteredProjects() {
    /** 登録したプロジェクトの保存領域。 */
    const projects: Project[] = []
    repository.add.mockImplementation(/** @param project 登録要求で保存先へ渡されたプロジェクト。 */ project => { projects.push(project) })
    repository.all.mockImplementation(() => [...projects])
  }
})
