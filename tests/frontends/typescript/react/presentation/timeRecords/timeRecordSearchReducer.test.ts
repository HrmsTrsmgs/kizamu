// @vitest-environment node
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it } from 'vitest'
import {
  initialTimeRecordSearchViewState,
  searchTimeRecords,
  timeRecordSearchReducer,
  type TimeRecordSearchViewAction,
} from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordSearchReducer'

/** 検索の期間として選ぶ日本時間の日付。 */
const 当日 = Temporal.PlainDate.from('2026-08-02')

describe('記録の検索条件', () => {
  describe('日付による絞り込み', () => {
    /** 当日が始まる直前に開始した記録。 */
    let 前日の最後の記録: TimeRecord
    /** 日本時間の当日0時ちょうどに開始した記録。 */
    let 当日の最初の記録: TimeRecord
    /** 当日が終わる直前に開始した記録。 */
    let 当日の最後の記録: TimeRecord
    /** 日本時間の翌日0時ちょうどに開始した記録。 */
    let 翌日の最初の記録: TimeRecord
    /** 当日の前後の境界を含む検索対象。 */
    let records: readonly TimeRecord[]

    beforeEach(() => {
      前日の最後の記録 = arrangeRecord('2026-08-01T23:59:59.999+09:00')
      当日の最初の記録 = arrangeRecord('2026-08-02T00:00:00+09:00')
      当日の最後の記録 = arrangeRecord('2026-08-02T23:59:59.999+09:00')
      翌日の最初の記録 = arrangeRecord('2026-08-03T00:00:00+09:00')
      records = [前日の最後の記録, 当日の最初の記録, 当日の最後の記録, 翌日の最初の記録]
    })

    it('条件を選ばなければすべての記録を渡された順に取得できます', () => {
      searchTimeRecords(initialTimeRecordSearchViewState, [翌日の最初の記録, 前日の最後の記録])
        .should.toStrictEqual([翌日の最初の記録, 前日の最後の記録])
    })

    it('開始日を選ぶと日本時間でその日の0時以降に開始した記録だけを取得できます', () => {
      searchTimeRecords(arrangeSearchState({ type: 'startDateChanged', date: 当日 }), records)
        .should.toStrictEqual([当日の最初の記録, 当日の最後の記録, 翌日の最初の記録])
    })

    // 記録検索・Reactの検索条件 3: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('終了日を選ぶと日本時間でその日のうちに開始した記録までを取得できます', () => {
      searchTimeRecords(arrangeSearchState({ type: 'endDateChanged', date: 当日 }), records)
        .should.toStrictEqual([前日の最後の記録, 当日の最初の記録, 当日の最後の記録])
    })

    // 記録検索・Reactの検索条件 4: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('開始日と終了日に同じ日を選ぶとその日に開始した記録だけを取得できます', () => {
      searchTimeRecords(arrangeSearchState({ type: 'startDateChanged', date: 当日 }, { type: 'endDateChanged', date: 当日 }), records)
        .should.toStrictEqual([当日の最初の記録, 当日の最後の記録])
    })

    // 記録検索・Reactの検索条件 5: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('選んだ開始日と終了日を空に戻すとすべての記録を取得できます', () => {
      searchTimeRecords(
        arrangeSearchState(
          { type: 'startDateChanged', date: 当日 }, { type: 'endDateChanged', date: 当日 },
          { type: 'startDateChanged', date: null }, { type: 'endDateChanged', date: null }),
        records).should.toStrictEqual(records)
    })
  })

  describe('プロジェクトによる絞り込み', () => {
    /** 検索で選ぶプロジェクト。 */
    let 開発: Project
    /** 開発に属する、当日に開始した記録。 */
    let 開発の記録: TimeRecord
    /** 開発とは別のプロジェクトに属する、当日に開始した記録。 */
    let 調査の記録: TimeRecord
    /** 所属のない、当日に開始した記録。 */
    let 未指定の記録: TimeRecord
    /** 所属の異なる三件の検索対象。 */
    let records: readonly TimeRecord[]

    beforeEach(() => {
      開発 = new Project('開発', 'development')
      開発の記録 = arrangeRecord('2026-08-02T09:00:00+09:00', 開発)
      調査の記録 = arrangeRecord('2026-08-02T10:00:00+09:00', new Project('調査', 'research'))
      未指定の記録 = arrangeRecord('2026-08-02T11:00:00+09:00')
      records = [開発の記録, 調査の記録, 未指定の記録]
    })

    // 記録検索・Reactの検索条件 6: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('プロジェクトを選ぶとそのプロジェクトの記録だけを取得できます', () => {
      searchTimeRecords(arrangeSearchState({ type: 'projectSelected', project: 開発 }), records)
        .should.toStrictEqual([開発の記録])
    })

    // 記録検索・Reactの検索条件 7: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('未指定を選ぶと所属のない記録だけを取得できます', () => {
      searchTimeRecords(arrangeSearchState({ type: 'projectSelected', project: null }), records)
        .should.toStrictEqual([未指定の記録])
    })

    // 記録検索・Reactの検索条件 8: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('プロジェクトを選んだ後にすべてへ戻すとすべての記録を取得できます', () => {
      searchTimeRecords(
        arrangeSearchState({ type: 'projectSelected', project: 開発 }, { type: 'projectSelected', project: undefined }),
        records).should.toStrictEqual(records)
    })

    // 記録検索・Reactの検索条件 9: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('開始日とプロジェクトを選ぶと両方の条件を満たす記録だけを取得できます', () => {
      const 前日の開発の記録 = arrangeRecord('2026-08-01T09:00:00+09:00', 開発)
      searchTimeRecords(
        arrangeSearchState({ type: 'startDateChanged', date: 当日 }, { type: 'projectSelected', project: 開発 }),
        [前日の開発の記録, ...records]).should.toStrictEqual([開発の記録])
    })
  })

  describe('検索欄の開閉', () => {
    // 記録検索・Reactの検索条件 10: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('生成直後は検索欄が閉じています', () => {
      initialTimeRecordSearchViewState.should.have.property('isOpen', false)
    })

    // 記録検索・Reactの検索条件 11: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('開くと検索欄が開いた状態になります', () => {
      arrangeSearchState({ type: 'searchOpened' }).should.have.property('isOpen', true)
    })

    // 記録検索・Reactの検索条件 12: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('開いた検索欄を閉じると閉じた状態になります', () => {
      arrangeSearchState({ type: 'searchOpened' }, { type: 'searchClosed' }).should.have.property('isOpen', false)
    })
  })

  describe('選んでいるプロジェクトの読み取り', () => {
    /** 検索で選ぶプロジェクト。 */
    let 開発: Project

    beforeEach(() => {
      開発 = new Project('開発', 'development')
    })

    // 記録検索・Reactの検索条件 13: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('プロジェクトを選ぶとそのプロジェクトを選んでいる状態になります', () => {
      arrangeSearchState({ type: 'projectSelected', project: 開発 }).should.have.property('project', 開発)
    })

    // 記録検索・Reactの検索条件 14: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('未指定を選ぶとすべてではなく所属のない記録を選んでいる状態になります', () => {
      arrangeSearchState({ type: 'projectSelected', project: null }).should.have.property('project', null)
    })

    // 記録検索・Reactの検索条件 15: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('プロジェクトを選んだ後にすべてへ戻すとすべてのプロジェクトを選んでいる状態に戻ります', () => {
      arrangeSearchState({ type: 'projectSelected', project: 開発 }, { type: 'projectSelected', project: undefined })
        .should.have.property('project', undefined)
    })
  })
})

/**
 * 検索欄を生成した直後から、指定した入力を順に反映します。
 * @param actions 検索条件の入力。先頭から順に反映します。
 * @returns すべての入力を反映した検索条件。
 */
function arrangeSearchState(...actions: readonly TimeRecordSearchViewAction[]) {
  return actions.reduce(timeRecordSearchReducer, initialTimeRecordSearchViewState)
}

/**
 * 指定した時刻に開始した記録を用意します。識別子には開始時刻の表記を使います。
 * @param startedAt 日本時間のオフセットを付けた開始時刻。
 * @param project 記録の所属先。省略時は所属なし。
 * @returns 開始の30分後に終了した作業記録。
 */
function arrangeRecord(startedAt: string, project?: Project): TimeRecord {
  const instant = Temporal.Instant.from(startedAt)
  return new TimeRecord(startedAt, instant, instant.add({ minutes: 30 }), project)
}
