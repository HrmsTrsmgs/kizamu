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

  test('保存済みのプロジェクトの一覧を取得できます', async () => {
    arrangeListedProjects(開発, 調査)

    await tested.getProjects().should.resolves.have.deep.members([開発, 調査])
  })

  /**
   * 指定したプロジェクトが保存済み一覧として取得できる前提を用意します。
   * @param projects 一覧取得で保存済みとして返すプロジェクト。
   */
  function arrangeListedProjects(...projects: Project[]) {
    repository.all.mockResolvedValue(projects)
  }

  test('登録すると指定された名前のプロジェクトが保存されます', async () => {
    await tested.register('開発')

    repository.add.mock.calls.map(([project]) => project.name).should.toStrictEqual(['開発'])
  })

  test('登録すると指定された名前のプロジェクトが返ります', async () => {
    await tested.register('開発').should.resolves.have.property('name', '開発')
  })

  test('登録したプロジェクトは一覧でも同じ識別子を返します', async () => {
    /** 一覧と照合する識別子を含む登録結果。 */
    const 登録結果 = await tested.register('開発')

    /** 登録済みの識別子を確認する一覧。 */
    const 一覧 = await tested.getProjects()

    登録結果.should.have.property('id').that.is.a('string').and.matches(/\S/)
    一覧.map(
      /** @param it 一覧から識別子を取り出すプロジェクト。 */
      it => it.id).should.deep.equal([登録結果.id])
  })

  test('異なる二つのプロジェクトを登録すると別々の識別子を返します', async () => {
    /** 一件目に発行された識別子を持つプロジェクト。 */
    const 開発 = await tested.register('開発')

    /** 一件目と異なる識別子を持つことを確かめる二件目の結果。 */
    const 調査 = await tested.register('調査')

    開発.should.have.property('id').that.is.a('string').and.matches(/\S/)
    調査.should.have.property('id').that.is.a('string').and.matches(/\S/).and.not.equal(開発.id)
  })

  /** 登録したプロジェクトを記憶し、後の一覧取得で追加順に返します。 */
  function arrangeRepositoryKeepingRegisteredProjects() {
    /** 登録したプロジェクトの保存領域。 */
    const projects: Project[] = []
    repository.add.mockImplementation(/** @param project 登録要求で保存先へ渡されたプロジェクト。 */ async project => { projects.push(project) })
    repository.all.mockImplementation(async () => [...projects])
  }
})
