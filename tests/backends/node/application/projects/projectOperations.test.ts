import { beforeEach, describe, test } from 'vitest'
import { Project } from 'kizamu-domain-typescript'
import { ProjectOperations } from '../../../../../src/backends/node/application/projects/projectOperations.js'
import { createProjectRepositoryMock } from '../../test/createProjectRepositoryMock.js'

describe('ProjectOperations', () => {
  /** ケースごとに一覧応答と追加要求を観測する保存先。 */
  let repository: ReturnType<typeof createProjectRepositoryMock>
  /** ケースの登録と一覧を扱う操作。 */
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

  // 06-アーカイブ-08 アーカイブ操作は未実装です。指定した一件だけをアーカイブ済みにして保存するRedで解除します。
  test.skip('本人のプロジェクトのうち二件目を指定するとその一件だけをアーカイブ済みにして保存します', () => {
    arrangeListedProjects(new Project('開発', 'development'), new Project('調査', 'research'))

    tested.archive('research')

    repository.replace.mock.calls.map(([project]) => ({
      id: project.id,
      isArchived: project.isArchived,
    })).should.toStrictEqual([{ id: 'research', isArchived: true }])
  })

  /** 登録したプロジェクトを記憶し、後の一覧取得で追加順に返します。 */
  function arrangeRepositoryKeepingRegisteredProjects() {
    /** 登録したプロジェクトの保存領域。 */
    const projects: Project[] = []
    repository.add.mockImplementation(/** @param project 登録要求で保存先へ渡されたプロジェクト。 */ project => { projects.push(project) })
    repository.all.mockImplementation(() => [...projects])
  }
})
