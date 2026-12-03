import type { Project } from 'kizamu-domain-typescript'

/** プロジェクトの登録結果と一覧の各要素に共通するHTTP応答。 */
type ProjectResponse = {
  /** プロジェクトの表示名。 */
  name: string
  /** 保存先で割り当てられた識別子。識別子がなければJSONでは省略されます。 */
  id: string | undefined
}

/**
 * APIが公開する名前と識別子をプロジェクトから取り出します。
 * @param project 登録結果または一覧に表示するプロジェクト。
 */
export function toProjectResponse(project: Project): ProjectResponse {
  return { name: project.name, id: project.id }
}
