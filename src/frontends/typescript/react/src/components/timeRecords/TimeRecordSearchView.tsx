import type { ReactNode } from 'react'
import type { Project, TimeRecord } from 'kizamu-domain-typescript'

/** 検索の対象と、プロジェクトの選択肢。 */
type TimeRecordSearchViewProps = {
  /** 検索の対象となる、プロジェクトを限定しない作業記録の一覧。 */
  records: readonly TimeRecord[]
  /** 検索条件の選択肢に並べる登録済みのプロジェクト。 */
  projects: readonly Project[]
}

/**
 * 期間とプロジェクトの入力欄と、条件に合う作業記録の一覧を表示する契約です。現在は未実装エラーを送出します。
 * @param _props 検索の対象となる記録と、プロジェクトの選択肢。
 * @returns 契約上は、検索条件の入力欄と検索結果の一覧。
 * @throws {Error} 現在は未実装のため、常に送出します。
 */
// eslint-disable-next-line @typescript-eslint/no-unused-vars
export default function TimeRecordSearchView(_props: TimeRecordSearchViewProps): ReactNode {
  throw new Error('Not implemented')
}
