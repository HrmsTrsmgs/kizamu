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

  test('保存済みのプロジェクトの改名は成功し一覧では識別子を保ったまま新しい名前を返します', () => {
    arrangeFor保存済みのプロジェクトの改名は成功し一覧では識別子を保ったまま新しい名前を返します(new Project('開発', 'development'))

    tested.rename('development', '製品開発').should.equal(true)

    tested.getProjects().should.toStrictEqual([new Project('製品開発', 'development')])
  })

  /**
   * 指定したプロジェクトが保存済みで、同じ識別子の置き換え後は更新した値を一覧から取得できる保存先を用意します。
   * @param project 保存済みのプロジェクト。
   */
  function arrangeFor保存済みのプロジェクトの改名は成功し一覧では識別子を保ったまま新しい名前を返します(project: Project) {
    /** 現在保存しているプロジェクト。 */
    let 保存済み = project
    repository.replace.mockImplementation(
      /** @param replacement 保存先で同じ識別子のプロジェクトを置き換える値。 */
      replacement => {
        if (replacement.id !== 保存済み.id) return false
        保存済み = replacement
        return true
      })
    repository.all.mockImplementation(() => [保存済み])
  }

  test('保存先が置き換えに失敗すると名前変更は失敗を返します', () => {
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
