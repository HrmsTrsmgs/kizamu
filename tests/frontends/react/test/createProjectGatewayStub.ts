import { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from '../../../../src/frontends/react/src/presentation/projects/projectGateway'

/** 空のプロジェクト一覧を返し、登録時には指定名のプロジェクトを返す通信の代役を作ります。 */
export function createProjectGatewayStub(): ProjectGateway {
  return { getProjects: async () => [], registerProject:
    /** @param name 登録または入力するプロジェクト名。 */
    async name => new Project(name) }
}
