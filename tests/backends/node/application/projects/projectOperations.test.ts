import { test, vi } from 'vitest'
import { Project } from 'kizamu-domain-typescript'
import { ProjectOperations } from '../../../../../src/backends/node/application/projects/projectOperations.js'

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

  repository.add.mock.calls.map(([project]) => project.name).should.toStrictEqual(['開発'])
})

test('登録すると指定された名前のプロジェクトが返ります', () => {
  /** 登録結果として呼び出し元に返るプロジェクトを確認する操作。 */
  const tested = new ProjectOperations(保存先を用意する())

  tested.register('開発').name.should.equal('開発')
})

test('登録したプロジェクトは一覧でも同じ識別子を返します', () => {
  /** 登録後の内容を一覧から取得できる検証対象。 */
  const tested = 登録を保持するサービスを用意する()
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
  /** 登録後の内容を一覧から取得できる検証対象。 */
  const tested = 登録を保持するサービスを用意する()
  /** 一件目に発行された識別子を持つプロジェクト。 */
  const 開発 = tested.register('開発')

  /** 一件目と異なる識別子を持つことを確かめる二件目の結果。 */
  const 調査 = tested.register('調査')

  開発.should.have.property('id').that.is.a('string').and.matches(/\S/)
  調査.should.have.property('id').that.is.a('string').and.matches(/\S/).and.not.equal(開発.id)
})

/** 登録内容を記憶し、後続の一覧取得で追加順に返す操作を用意します。 */
function 登録を保持するサービスを用意する() {
  /** 登録したプロジェクトを同じ識別子のまま保持する保存領域。 */
  const projects: Project[] = []
  return new ProjectOperations({
    add:
      /** @param project メモリ上の保存先に追加するプロジェクト。 */
      project => { projects.push(project) },
    all: () => [...projects],
  })
}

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
