import type { Project, TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'

/** 記録の検索欄で選んでいる条件。 */
export type TimeRecordSearchViewState = Readonly<{
  /** 検索する期間の最初の日。日本時間の日付として扱います。null は始まりを限定しません。 */
  startDate: Temporal.PlainDate | null
  /** 検索する期間の最後の日。日本時間の日付として扱い、この日を期間に含みます。null は終わりを限定しません。 */
  endDate: Temporal.PlainDate | null
  /** 検索する所属先。null は所属のない記録、undefined はすべての記録を表します。 */
  project: Project | null | undefined
}>

/** 検索条件の入力を表すイベント。 */
export type TimeRecordSearchViewAction =
  | {
    /** 検索欄を開く操作の識別子。選んでいる条件は変えません。 */
    type: 'searchOpened'
  }
  | {
    /** 検索欄を閉じる操作の識別子。選んでいる条件は変えません。 */
    type: 'searchClosed'
  }
  | {
    /** 期間の最初の日が変更されたことを示す識別子。 */
    type: 'startDateChanged'
    /** 入力された日付。空にした場合は null。 */
    date: Temporal.PlainDate | null
  }
  | {
    /** 期間の最後の日が変更されたことを示す識別子。 */
    type: 'endDateChanged'
    /** 入力された日付。空にした場合は null。 */
    date: Temporal.PlainDate | null
  }
  | {
    /** 検索する所属先が選ばれたことを示す識別子。 */
    type: 'projectSelected'
    /** 選んだプロジェクト。未指定は null、すべては undefined。 */
    project: Project | null | undefined
  }

/** 期間もプロジェクトも絞り込んでいない、検索欄を開いた直後の状態。 */
export const initialTimeRecordSearchViewState: TimeRecordSearchViewState = {
  startDate: null,
  endDate: null,
  project: undefined,
}

/**
 * 検索条件の入力を検索欄の状態へ反映します。現在は未実装エラーを送出します。
 * @param _state 入力を反映する前の検索条件。
 * @param _action 変更された検索条件を表すイベント。
 * @returns 契約上は、変更された条件だけを置き換えた新しい状態。
 * @throws {Error} 現在は未実装のため、常に送出します。
 */
// eslint-disable-next-line @typescript-eslint/no-unused-vars
export function timeRecordSearchReducer(_state: TimeRecordSearchViewState, _action: TimeRecordSearchViewAction): TimeRecordSearchViewState {
  throw new Error('Not implemented')
}

/**
 * 選んでいる条件をすべて満たす記録を取り出します。現在は条件を見ず、渡された記録をすべて渡された順のまま返します。
 * @param _state 検索欄で選んでいる条件。
 * @param records 検索の対象となる作業記録の一覧。
 * @returns 契約上は、条件を満たす記録を元の順序で並べた一覧。現在は渡された記録と同じ内容・順序の一覧。
 */
export function searchTimeRecords(_state: TimeRecordSearchViewState, records: readonly TimeRecord[]): readonly TimeRecord[] {
  return records
}
