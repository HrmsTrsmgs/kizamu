import { test, vi } from 'vitest'
import { Project } from 'kizamu-domain-typescript'
import { ProjectOperations } from '../../../../src/backends/node/application/projectOperations.js'

test('登録すると指定された名前のプロジェクトが保存されます', () => {
  const repository = { add: vi.fn() }
  const tested = new ProjectOperations(repository)

  tested.register('開発')

  repository.add.mock.calls.should.toStrictEqual([[new Project('開発')]])
})

test('登録すると指定された名前のプロジェクトが返ります', () => {
  const tested = new ProjectOperations({ add: vi.fn() })

  tested.register('開発').should.toStrictEqual(new Project('開発'))
})
