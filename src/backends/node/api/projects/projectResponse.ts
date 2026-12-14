import { transformInto } from '@typesugar/mapper'
import type { ProjectResponse } from 'kizamu-api-typescript'
import type { Project } from 'kizamu-domain-typescript'

/**
 * プロジェクトを API の登録結果・一覧の応答形式で表します。
 * @param project 登録結果または一覧に表示するプロジェクト。
 * @returns プロジェクト名と識別子の項目を持つ応答データ。識別子が未設定の場合は id が undefined となり、JSON 化すると項目自体が省略されます。
 */
export function toProjectResponse(project: Project): ProjectResponse {
  return transformInto<Project, ProjectResponse>(project)
}
