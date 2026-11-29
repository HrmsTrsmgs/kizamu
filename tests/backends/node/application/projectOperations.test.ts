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

function 保存先を用意する(...projects: Project[]) {
  return { add: vi.fn(), all: vi.fn().mockReturnValue(projects) }
}
