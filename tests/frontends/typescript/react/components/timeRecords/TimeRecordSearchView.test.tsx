import { fireEvent, render, screen, within } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import TimeRecordListView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordListView'
import TimeRecordSearchView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordSearchView'

vi.mock('../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordListView', () => ({
  /** 検索結果として一覧表示へ伝える記録を観測する代役。 */
  default: vi.fn(() => null)
}))

/** 選択肢に表示し、検索で選ぶプロジェクト。 */
const 開発 = new Project('開発', 'development')
/** 開発の次に表示する別のプロジェクト。 */
const 調査 = new Project('調査', 'research')
/** 同じ名前で登録された二つのプロジェクトの一つ目。 */
const 同名の一つ目 = new Project('同名', 'same-1')
/** 一つ目と同じ名前で登録された別のプロジェクト。 */
const 同名の二つ目 = new Project('同名', 'same-2')
/** 日本時間の8月1日に開始した、開発に属する記録。 */
const 一日の開発の記録 = new TimeRecord(
  'development-1', Temporal.Instant.from('2026-08-01T09:00:00+09:00'), Temporal.Instant.from('2026-08-01T10:00:00+09:00'), 開発)
/** 日本時間の8月2日に開始した、所属のない記録。 */
const 二日の未指定の記録 = new TimeRecord(
  'unassigned-2', Temporal.Instant.from('2026-08-02T09:00:00+09:00'), Temporal.Instant.from('2026-08-02T10:00:00+09:00'))

describe('TimeRecordSearchView', () => {
  /** 検索対象の記録を差し替えて再描画する操作。 */
  let rerender: ReturnType<typeof render>['rerender']

  beforeEach(() => {
    vi.clearAllMocks()
    ;({ rerender } = render(
      <TimeRecordSearchView records={[一日の開発の記録, 二日の未指定の記録]} projects={[開発, 調査]} />))
  })

  it('条件を入力する前は渡されたすべての記録を一覧へ渡します', () => {
    検索結果().should.toStrictEqual([一日の開発の記録, 二日の未指定の記録])
  })

  it('プロジェクトの選択肢にすべてと未指定と登録済みのプロジェクトを順に表示します', () => {
    within(プロジェクト欄()).getAllByRole('option').map(option => option.textContent)
      .should.deep.equal(['すべて', '未指定', '開発', '調査'])
  })

  it('同じ名前のプロジェクトを含む一覧へ更新しても選択肢を渡された順にすべて表示します', () => {
    同名のプロジェクトだけを表示する()

    rerender(<TimeRecordSearchView
      records={[一日の開発の記録, 二日の未指定の記録]} projects={[調査, 同名の一つ目, 同名の二つ目]} />)

    within(プロジェクト欄()).getAllByRole('option').map(option => option.textContent)
      .should.deep.equal(['すべて', '未指定', '調査', '同名', '同名'])
  })

  // 記録検索・Reactの検索欄 3: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('開始日を入力するとその日以降に開始した記録だけを一覧へ渡します', () => {
    fireEvent.change(screen.getByLabelText('開始日'), { target: { value: '2026-08-02' } })

    検索結果().should.toStrictEqual([二日の未指定の記録])
  })

  // 記録検索・Reactの検索欄 4: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('終了日を入力するとその日までに開始した記録だけを一覧へ渡します', () => {
    fireEvent.change(screen.getByLabelText('終了日'), { target: { value: '2026-08-01' } })

    検索結果().should.toStrictEqual([一日の開発の記録])
  })

  // 記録検索・Reactの検索欄 5: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('プロジェクトを選ぶとそのプロジェクトの記録だけを一覧へ渡します', () => {
    プロジェクトを選ぶ('開発')

    検索結果().should.toStrictEqual([一日の開発の記録])
  })

  // 記録検索・Reactの検索欄 6: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('未指定を選ぶと所属のない記録だけを一覧へ渡します', () => {
    プロジェクトを選ぶ('未指定')

    検索結果().should.toStrictEqual([二日の未指定の記録])
  })

  // 記録検索・Reactの検索欄 7: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('プロジェクトを選んだまま記録が増えると条件に合う記録だけを一覧に加えます', () => {
    const 増えた開発の記録 = TimeRecord.start('development-3', Temporal.Instant.from('2026-08-03T09:00:00+09:00')).assignProject(開発)
    const 増えた調査の記録 = TimeRecord.start('research-3', Temporal.Instant.from('2026-08-03T09:00:00+09:00')).assignProject(調査)
    プロジェクトを選ぶ('開発')

    rerender(<TimeRecordSearchView
      records={[一日の開発の記録, 二日の未指定の記録, 増えた開発の記録, 増えた調査の記録]} projects={[開発, 調査]} />)

    検索結果().should.toStrictEqual([一日の開発の記録, 増えた開発の記録])
  })

  /**
   * 同じ名前の二つのプロジェクトだけを選択肢にして再描画します。
   */
  function 同名のプロジェクトだけを表示する() {
    rerender(<TimeRecordSearchView
      records={[一日の開発の記録, 二日の未指定の記録]} projects={[同名の一つ目, 同名の二つ目]} />)
  }
})

/**
 * 検索結果として最後に一覧表示へ渡された記録を取得します。
 * @returns 一覧表示が最後に受け取った、表示順の記録。
 * @throws Error 一覧表示へまだ記録が渡されていない場合。
 */
function 検索結果() {
  /** 一覧表示が最後に受け取った表示設定。 */
  const props = vi.mocked(TimeRecordListView).mock.lastCall?.[0]
  if (!props) throw new Error('一覧表示へ記録が渡されていません')
  return props.records
}

/**
 * 検索するプロジェクトの選択欄を取得します。
 * @returns 「プロジェクト」のラベルが付いた選択欄。
 */
function プロジェクト欄() {
  return screen.getByRole('combobox', { name: 'プロジェクト' })
}

/**
 * 選択肢の表示名を指定して、検索するプロジェクトを選びます。
 * @param name 選択肢に表示されている名前。
 */
function プロジェクトを選ぶ(name: string) {
  const option = within(プロジェクト欄()).getByRole<HTMLOptionElement>('option', { name })
  fireEvent.change(プロジェクト欄(), { target: { value: option.value } })
}
