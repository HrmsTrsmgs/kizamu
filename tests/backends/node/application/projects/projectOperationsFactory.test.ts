import { beforeEach, test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { ProjectOperationsFactory } from '../../../../../src/backends/node/application/projects/projectOperationsFactory.js'
import type { UserProjectRepositoryProvider } from '../../../../../src/backends/node/application/projects/userProjectRepositoryProvider.js'
import { createProjectRepositoryMock } from '../../test/createProjectRepositoryMock.js'

/** プロジェクトの登録先を決める利用者。 */
let 本人: User
/** 本人の保存先として返し、登録するプロジェクトを記録する代役。 */
let repository: ReturnType<typeof createProjectRepositoryMock>
/** どの利用者に保存先を要求したかを記録するプロバイダー。 */
const repositories = {
  /** 指定の利用者に対応する保存先を返す代役。 */
  for: vi.fn<UserProjectRepositoryProvider['for']>()
}
/** 利用者と保存先を結び付けるプロジェクト操作ファクトリー。 */
let tested: ProjectOperationsFactory

beforeEach(() => {
  本人 = new User('first-user')
  repository = createProjectRepositoryMock()
  repositories.for.mockReset()
  repositories.for.mockReturnValue(repository)
  tested = new ProjectOperationsFactory(repositories)
})

test('利用者を指定すると本人の保存先に登録する操作が得られます', async () => {
  await tested.for(本人).register('開発')

  repositories.for.mock.calls.should.toStrictEqual([[本人]])
  repository.add.mock.calls.map(([project]) => project.name).should.toStrictEqual(['開発'])
})
