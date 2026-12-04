import { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from '../../../../../src/frontends/typescript/react/src/presentation/projects/projectGateway'

/** 空のプロジェクト一覧を返し、登録時には指定名のプロジェクトを返す通信の代役を作ります。 */
export function createProjectGatewayStub(): ProjectGateway {
  return { getProjects: async () => [], registerProject:
    /** @param name 登録または入力するプロジェクト名。 */
    async name => new Project(name) }
}

/**
 * 既定の正常な応答のうち指定した操作だけを差し替えます。
 * @param overrides テストで既定の正常な応答から差し替える操作。
 */
export function createProjectGatewayStubWith(overrides: Partial<ProjectGateway>): ProjectGateway {
  return { ...createProjectGatewayStub(), ...overrides }
}
