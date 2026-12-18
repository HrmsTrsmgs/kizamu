import { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from '../../../../../src/frontends/typescript/react/src/presentation/projects/projectGateway'

/**
 * 空のプロジェクト一覧を返し、登録時には指定名のプロジェクトを返す通信の代役を作ります。
 * @returns 一覧の取得と指定された名前の登録が正常に完了するプロジェクト通信用の代役。
 */
export function createProjectGatewayStub(): ProjectGateway {
  return {
    /**
     * 登録済みのプロジェクトがない状態の一覧を返します。
     * @returns 空のプロジェクト一覧で完了するPromise。
     */
    getProjects: async () => [],
    /** 指定したプロジェクトの名前変更を正常に完了します。 */
    renameProject: async () => {},
    /**
     * 指定された名前でプロジェクトを登録した結果を返します。この代役では保存済みの識別子を割り当てません。
     * @returns 入力した名前を保持し、識別子が未設定のプロジェクトで完了するPromise。
     */
    registerProject:
      /** @param name 登録または入力するプロジェクト名。 */
      async name => new Project(name)
  }
}

/**
 * 既定の正常な応答のうち指定した操作だけを差し替えます。
 * @param overrides テストで既定の正常な応答から差し替える操作。
 * @returns 指定の操作だけを差し替え、残りは既定の正常応答を返すプロジェクト通信。
 */
export function createProjectGatewayStubWith(overrides: Partial<ProjectGateway>): ProjectGateway {
  return { ...createProjectGatewayStub(), ...overrides }
}
