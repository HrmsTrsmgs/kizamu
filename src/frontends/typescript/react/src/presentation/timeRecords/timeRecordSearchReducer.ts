import { japanTimeZone, TimeRecordSearchCriteria, type Project, type TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'

/** 記録の検索欄の開閉と、選んでいる条件。 */
export type TimeRecordSearchViewState = Readonly<{
  /** 検索欄を開いているかどうか。初期状態は閉じています。 */
  isOpen: boolean
  /** 検索する期間の最初の日。日本時間の日付として扱います。null は始まりを限定しません。 */
  startDate: Temporal.PlainDate | null
  /** 検索する期間の最後の日。日本時間の日付として扱い、この日を期間に含みます。null は終わりを限定しません。 */
  endDate: Temporal.PlainDate | null
  /** 検索する所属先。null は所属のない記録、undefined はすべての記録を表します。 */
  project: Project | null | undefined
}>

/** 検索欄の開閉と、検索条件の入力を表すイベント。 */
export type TimeRecordSearchViewAction =
  | {
    /** 検索欄を開く操作の識別子。 */
    type: 'searchOpened'
  }
  | {
    /** 検索欄を閉じる操作の識別子。 */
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

/** 検索欄を閉じ、期間もプロジェクトも絞り込んでいない初期状態。 */
export const initialTimeRecordSearchViewState: TimeRecordSearchViewState = {
  isOpen: false,
  startDate: null,
  endDate: null,
  project: undefined,
}

/**
 * 検索欄の開閉と検索条件の入力を、検索欄の状態へ反映します。現在は開始日の入力だけを反映し、終了日と所属の入力、検索欄の開閉は未実装エラーを送出します。
 * @param state 入力を反映する前の検索欄の状態。
 * @param action 検索欄の開閉、または検索条件の入力を表すイベント。
 * @returns 契約上は、入力を反映した新しい状態。検索条件の入力では、変更された条件だけを置き換えます。
 * @throws {Error} 開始日以外の入力は未実装のため、送出します。
 */
export function timeRecordSearchReducer(state: TimeRecordSearchViewState, action: TimeRecordSearchViewAction): TimeRecordSearchViewState {
  if (action.type === 'startDateChanged') {
    return { ...state, startDate: action.date }
  }
  throw new Error('Not implemented')
}

/**
 * 選んでいる条件をすべて満たす記録を取り出します。現在は開始日だけを条件とし、開始日を選んでいれば日本時間のその日の0時以降に開始した記録を、渡された順のまま返します。
 * @param state 検索欄で選んでいる条件。
 * @param records 検索の対象となる作業記録の一覧。
 * @returns 契約上は、条件を満たす記録を元の順序で並べた一覧。現在は開始日の条件に一致する記録を渡された順に並べた一覧。
 */
export function searchTimeRecords(state: TimeRecordSearchViewState, records: readonly TimeRecord[]): readonly TimeRecord[] {
  if (state.startDate === null) {
    return records
  }
  /** 選んだ開始日の日本時間0時の時点。 */
  const startOfDay = state.startDate.toZonedDateTime({ timeZone: japanTimeZone }).toInstant()
  /** 選んだ開始日の0時以降に開始した記録だけに一致する検索条件。 */
  const criteria = new TimeRecordSearchCriteria().startedFrom(startOfDay)
  return records.filter((record) => criteria.matches(record))
}
