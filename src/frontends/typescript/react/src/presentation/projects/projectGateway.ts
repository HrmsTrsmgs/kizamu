import type { Project } from 'kizamu-domain-typescript'

/**
 * ログイン中の利用者のプロジェクト一覧取得と登録を画面から依頼する窓口。
 * 各操作は、再認証が必要になった場合は AuthenticationRequiredError で、それ以外の失敗は通常の例外で Promise が拒否されます。
 */
export type ProjectGateway = {
  /**
   * サーバーから現在の登録済みプロジェクトを取得します。
   * @returns サーバーが返した順の一覧を返す Promise。
   */
  getProjects: () => Promise<readonly Project[]>
  /**
   * 入力した名前でプロジェクトの新規登録を要求します。
   * @param name 利用者が登録しようとするプロジェクト名。
   * @returns サーバーで登録が確定したプロジェクトを返す Promise。
   */
  registerProject: (name: string) => Promise<Project>
}
