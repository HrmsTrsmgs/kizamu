import { vi } from 'vitest'
import type { ProjectRepository } from '../../../../src/backends/node/application/projects/projectRepository.js'

/** プロジェクトの追加要求を記録し、一覧応答を設定する保存先を作ります。 */
export function createProjectRepositoryMock() {
  return {
    /** 保存先への追加要求を記録する代役。 */
    add: vi.fn<ProjectRepository['add']>(),
    /** 保存先から返す一覧を用意する代役。 */
    all: vi.fn<ProjectRepository['all']>().mockResolvedValue([]),
  }
}
