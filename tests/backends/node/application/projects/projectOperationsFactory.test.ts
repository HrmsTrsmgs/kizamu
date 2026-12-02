import { test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { ProjectOperationsFactory } from '../../../../../src/backends/node/application/projects/projectOperationsFactory.js'
import type { UserProjectRepositoryProvider } from '../../../../../src/backends/node/application/projects/userProjectRepositoryProvider.js'
import { createProjectRepositoryMock } from '../../test/createProjectRepositoryMock.js'

test('利用者を指定すると本人の保存先に登録する操作が得られます', () => {
  /** プロジェクトの登録先を決める利用者。 */
  const 本人 = new User('first-user')
  /** 本人の保存先として返し、登録するプロジェクトを記録する代役。 */
  const repository = createProjectRepositoryMock()
  /** どの利用者に保存先を要求したかを記録するプロバイダー。 */
  const repositories = {
    /** 指定の利用者に対応する保存先を返す代役。 */
    for: vi.fn<UserProjectRepositoryProvider['for']>().mockReturnValue(repository)
  }
  /** 本人を指定して作った操作が、その本人の保存先へ登録することを確認するファクトリー。 */
  const tested = new ProjectOperationsFactory(repositories)

  tested.for(本人).register('開発')

  repositories.for.mock.calls.should.toStrictEqual([[本人]])
  repository.add.mock.calls.map(([project]) => project.name).should.toStrictEqual(['開発'])
})
