import type { Project } from 'kizamu-domain-typescript'

/** ログイン中の利用者のプロジェクト一覧取得と登録を画面から依頼する窓口。 */
export type ProjectGateway = {
  /** サーバーが返した順のプロジェクト一覧を取得します。 */
  getProjects: () => Promise<readonly Project[]>
  /** 入力した名前で登録し、サーバーで確定したプロジェクトを返します。 */
  registerProject: (/** 登録または入力するプロジェクト名。 */ name: string) => Promise<Project>
}
