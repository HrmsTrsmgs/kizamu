import { test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { ProjectOperationsFactory } from '../../../../src/backends/node/application/projectOperationsFactory.js'

test('利用者を指定すると本人の保存先に登録する操作が得られます', () => {
  const 本人 = new User('first-user')
  const repository = { add: vi.fn() }
  const repositories = { for: vi.fn().mockReturnValue(repository) }
  const tested = new ProjectOperationsFactory(repositories)

  tested.for(本人).register('開発')

  repositories.for.mock.calls.should.toStrictEqual([[本人]])
  repository.add.mock.calls.map(([project]) => project.name).should.toStrictEqual(['開発'])
})
