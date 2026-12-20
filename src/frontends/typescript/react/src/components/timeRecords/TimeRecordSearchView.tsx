import type { ReactNode } from 'react'
import type { Project, TimeRecord } from 'kizamu-domain-typescript'
import TimeRecordListView from './TimeRecordListView'

/** 検索の対象と、プロジェクトの選択肢。 */
type TimeRecordSearchViewProps = {
  /** 検索の対象となる、プロジェクトを限定しない作業記録の一覧。 */
  records: readonly TimeRecord[]
  /** 検索条件の選択肢に並べる登録済みのプロジェクト。 */
  projects: readonly Project[]
}

/**
 * 渡された作業記録を、渡された順のまま検索結果として一覧表示へ渡します。条件による絞り込みと入力欄は未実装です。
 * @param props 検索の対象となる記録と、プロジェクトの選択肢。
 * @returns 検索結果を表示する一覧表示。
 */
export default function TimeRecordSearchView({ records }: TimeRecordSearchViewProps): ReactNode {
  return <TimeRecordListView records={records} />
}
