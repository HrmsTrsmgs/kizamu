import { transformInto } from '@typesugar/mapper'
import type { ProjectResponse } from 'kizamu-api-typescript'
import type { Project } from 'kizamu-domain-typescript'

/**
 * プロジェクトを API の登録結果・一覧の応答形式で表します。
 * @param project 登録結果または一覧に表示するプロジェクト。
 * @returns プロジェクト名と識別子の項目を持つ応答データ。
 * @throws {Error} プロジェクトに識別子が設定されていない場合。
 */
export function toProjectResponse(project: Project): ProjectResponse {
  if (project.id === undefined) throw new Error()
  return transformInto<Project, ProjectResponse>(project)
}
