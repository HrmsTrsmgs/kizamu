import { fireEvent, render, screen } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import type { ComponentProps } from 'react'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../../../../should.mjs'
import TimeRecorderPanel from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecorderPanel'
import TimeRecordTimesView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordTimesView'

vi.mock('../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordTimesView', () => ({
  /** パネルに表示する記録と時刻表示の条件の受け渡しを観測する代役。 */
  default: vi.fn(() => null)
}))

/** 操作欄の記録中表示と終了ボタンの条件となる未終了の記録。 */
const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))

describe('TimeRecorderPanel', () => {
  /** クリックによる記録操作の通知を観測する代役。 */
  let toggleRecording: Mock<ComponentProps<typeof TimeRecorderPanel>['toggleRecording']>

  beforeEach(() => {
    vi.clearAllMocks()
    toggleRecording = vi.fn<ComponentProps<typeof TimeRecorderPanel>['toggleRecording']>()
  })

  it.each([
    {
      /** 現在記録中の一件。記録中の項目がなければ null。 */
      activeRecord: null,
      /** この条件で画面に表示される状態名。 */
      status: '待機中'
    },
    {
      /** 現在記録中の一件。記録中の項目がなければ null。 */
      activeRecord: 記録,
      /** この条件で画面に表示される状態名。 */
      status: '記録中'
    },
  ])('進行中の記録の有無に応じて $status と表示します', ({ activeRecord, status }) => {
    arrangePanel({ activeRecord })

    screen.getByText(status, { selector: '.status-badge' }).should.toBeInTheDocument()
  })

  it.each([
    {
      /** 現在記録中の一件。記録中の項目がなければ null。 */
      activeRecord: null,
      /** 現在の記録状態で操作ボタンに期待する名前。 */
      buttonName: '記録を開始'
    },
    {
      /** 現在記録中の一件。記録中の項目がなければ null。 */
      activeRecord: 記録,
      /** 現在の記録状態で操作ボタンに期待する名前。 */
      buttonName: '記録を終了'
    },
  ])('進行中の記録の有無に応じて $buttonName ボタンを表示します', ({ activeRecord, buttonName }) => {
    arrangePanel({ activeRecord })

    screen.getByRole('button', { name: buttonName }).should.toBeInTheDocument()
  })

  it.each([
    {
      /** 記録の開始または終了を受け付けられるときに真。 */
      canOperate: false,
      /** 操作ボタンに期待する無効状態。 */
      disabled: true
    },
    { canOperate: true, disabled: false },
  ])('操作の可否が $canOperate の場合にボタンの無効状態を $disabled にします', ({ canOperate, disabled }) => {
    arrangePanel({ canOperate })

    screen.getByRole<HTMLButtonElement>('button').disabled.should.equal(disabled)
  })

  it('再読み込みの案内が不要な場合は記録操作が可能になるまで記録の状態確認を待つよう案内します', () => {
    /** 同じパネルに更新された記録操作の条件を渡す操作。 */
    const rerenderPanel = arrangePanel({ canOperate: false })

    screen.getByText('記録の状態を確認しています。しばらくお待ちください。').should.toBeVisible()

    rerenderPanel({ canOperate: true })

    should.not.exist(screen.queryByText('記録の状態を確認しています。しばらくお待ちください。'))
  })

  describe('最新状態が未確認のパネル', () => {
    beforeEach(() => {
      arrangePanel({ isStateUnconfirmed: true })
    })

    it('ページの再読み込みを案内します', () => {
      screen.getByRole('alert').should.toHaveTextContent('通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。')
    })

    it('再取得ボタンを表示しません', () => {
      should.not.exist(screen.queryByRole('button', { name: '再取得' }))
    })
  })

  it('記録中はラベル付きの時刻表示に進行中の記録を渡します', () => {
    arrangePanel({ activeRecord: 記録 })

    vi.mocked(TimeRecordTimesView).mock.calls.map(([props]) => props)
      .should.toStrictEqual([{
        /** テストで用意する一件の時間記録。 */
        record: 記録,
        /** 記録パネルの時刻に個別のアクセシブルな名前を付ける指定。 */
        labelled: true
      }])
  })

  describe('操作可能で最新状態を確認済みの待機中パネル', () => {
    beforeEach(() => {
      arrangePanel()
    })

    it('記録操作ボタンを押すと渡された操作を呼びます', () => {
      fireEvent.click(screen.getByRole('button', { name: '記録を開始' }))

      toggleRecording.should.have.callCount(1)
    })

    it('最新状態が確認できている場合は警告を表示しません', () => {
      should.not.exist(screen.queryByRole('alert'))
    })

    it('待機中は時刻表示を配置しません', () => {
      vi.mocked(TimeRecordTimesView).should.have.callCount(0)
    })
  })

  /**
   * 待機中で操作可能なパネルを描画し、必要な条件だけを上書きします。
   * @param overrides このケースで既定値から変更するコンポーネントのプロパティ。
   * @returns 初回の描画条件をもとに、指定したプロパティを変更して同じ操作欄を再描画する操作。
   */
  function arrangePanel(overrides: Partial<Omit<ComponentProps<typeof TimeRecorderPanel>, 'toggleRecording'>> = {}) {
    /** 初回の描画条件と再描画で維持する対象・操作。 */
    const props = { activeRecord: null, canOperate: true, isStateUnconfirmed: false, toggleRecording, ...overrides }
    /** 同じパネルの描画条件を更新する操作。 */
    const { rerender } = render(<TimeRecorderPanel {...props} />)
    return (changes: typeof overrides) => rerender(<TimeRecorderPanel {...props} {...changes} />)
  }
})
