import { test, vi } from 'vitest'
import { Project } from 'kizamu-domain-typescript'
import { ProjectOperations } from '../../../../src/backends/node/application/projectOperations.js'

test('保存済みのプロジェクトの一覧を取得できます', () => {
  const repository = 保存先を用意する(new Project('開発'), new Project('調査'))
  const tested = new ProjectOperations(repository)

  tested.getProjects().map(it => it.name).should.have.members(['開発', '調査'])
})

test('登録すると指定された名前のプロジェクトが保存されます', () => {
  const repository = 保存先を用意する()
  const tested = new ProjectOperations(repository)

  tested.register('開発')

  repository.add.mock.calls.should.toStrictEqual([[new Project('開発')]])
})

test('登録すると指定された名前のプロジェクトが返ります', () => {
  const tested = new ProjectOperations(保存先を用意する())

  tested.register('開発').should.toStrictEqual(new Project('開発'))
})

// 02-HTTP-02 Nodeの登録時に識別子を発行する工程で解除します。
test.skip('02-HTTP-02 登録したプロジェクトは一覧でも同じ識別子を返します', () => {
  const tested = 登録を保持するサービスを用意する()
  const 登録結果 = tested.register('開発')

  const 一覧 = tested.getProjects()

  登録結果.should.have.property('id').that.matches(/\S/)
  一覧.map(it => it.id).should.deep.equal([登録結果.id])
})

// 02-HTTP-04 一覧での識別子の保持と一件ずつ確認するため、複数登録の識別子を区別する工程で解除します。
test.skip('02-HTTP-04 異なる二つのプロジェクトを登録すると別々の識別子を返します', () => {
  const tested = 登録を保持するサービスを用意する()
  const 開発 = tested.register('開発')

  const 調査 = tested.register('調査')

  開発.should.have.property('id').that.matches(/\S/)
  調査.should.have.property('id').that.matches(/\S/).and.not.equal(開発.id)
})

function 登録を保持するサービスを用意する() {
  const projects: Project[] = []
  return new ProjectOperations({
    add: project => { projects.push(project) },
    all: () => [...projects],
  })
}

function 保存先を用意する(...projects: Project[]) {
  return { add: vi.fn(), all: vi.fn().mockReturnValue(projects) }
}
