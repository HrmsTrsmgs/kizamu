import type { ProjectResponse } from 'kizamu-api-typescript'
import type { Project } from 'kizamu-domain-typescript'

/**
 * APIが公開する名前と識別子をプロジェクトから取り出します。
 * @param project 登録結果または一覧に表示するプロジェクト。
 */
export function toProjectResponse(project: Project): ProjectResponse {
  return { name: project.name, id: project.id }
}
