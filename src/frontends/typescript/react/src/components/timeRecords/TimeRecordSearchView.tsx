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
 * プロジェクトの選択欄を表示し、渡された作業記録を渡された順のまま検索結果として一覧表示へ渡します。選択欄は選択肢を表示するだけで、選んだ値による絞り込みは未実装です。
 * @param props 検索の対象となる記録と、プロジェクトの選択肢。
 * @returns プロジェクトの選択欄と検索結果を表示する一覧表示。
 */
export default function TimeRecordSearchView({ records, projects }: TimeRecordSearchViewProps): ReactNode {
  return (
    <>
      <label>
        プロジェクト
        <select>
          <option>すべて</option>
          <option>未指定</option>
          {projects.map(/**
           * @param project 選択肢に表示する登録済みのプロジェクト。
           * @param index 同名のプロジェクトを区別する、渡された順の位置。
           */ (project, index) => (
            <option key={index}>{project.name}</option>
          ))}
        </select>
      </label>
      <TimeRecordListView records={records} />
    </>
  )
}
