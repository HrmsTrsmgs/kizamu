import { fireEvent, render, screen } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import type { ComponentProps } from 'react'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import { should } from '../../../../should.mjs'
import TimeRecorderPanel from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderPanel'
import TimeRecordTimesView from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecordTimesView'

vi.mock('../../../../../src/frontends/react/src/components/timeRecords/TimeRecordTimesView', () => ({ default: vi.fn(() => null) }))

const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))

describe('TimeRecorderPanel', () => {
  beforeEach(() => vi.clearAllMocks())

  it.each([
    { activeRecord: null, status: '待機中' },
    { activeRecord: 記録, status: '記録中' },
  ])('進行中の記録の有無に応じて $status と表示します', ({ activeRecord, status }) => {
    パネルを表示する({ activeRecord })

    screen.getByText(status, { selector: '.status-badge' }).should.toBeInTheDocument()
  })

  it.each([
    { activeRecord: null, buttonName: '記録を開始' },
    { activeRecord: 記録, buttonName: '記録を終了' },
  ])('進行中の記録の有無に応じて $buttonName ボタンを表示します', ({ activeRecord, buttonName }) => {
    パネルを表示する({ activeRecord })

    screen.getByRole('button', { name: buttonName }).should.toBeInTheDocument()
  })

  it.each([
    { canOperate: false, disabled: true },
    { canOperate: true, disabled: false },
  ])('操作の可否が $canOperate の場合にボタンの無効状態を $disabled にします', ({ canOperate, disabled }) => {
    パネルを表示する({ canOperate })

    screen.getByRole<HTMLButtonElement>('button').disabled.should.equal(disabled)
  })

  it('記録操作ボタンを押すと渡された操作を呼びます', () => {
    const toggleRecording = vi.fn()
    パネルを表示する({ toggleRecording })

    fireEvent.click(screen.getByRole('button', { name: '記録を開始' }))

    toggleRecording.should.have.callCount(1)
  })

  it('最新状態が未確認の場合はページの再読み込みを案内します', () => {
    パネルを表示する({ isStateUnconfirmed: true })

    screen.getByRole('alert').should.toHaveTextContent('通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。')
    should.not.exist(screen.queryByRole('button', { name: '再取得' }))
  })

  it('最新状態が確認できている場合は警告を表示しません', () => {
    パネルを表示する()

    should.not.exist(screen.queryByRole('alert'))
  })

  it('記録中はラベル付きの時刻表示に進行中の記録を渡します', () => {
    パネルを表示する({ activeRecord: 記録 })

    vi.mocked(TimeRecordTimesView).mock.calls.map(([props]) => props)
      .should.toStrictEqual([{ record: 記録, labelled: true }])
  })

  it('待機中は時刻表示を配置しません', () => {
    パネルを表示する()

    vi.mocked(TimeRecordTimesView).should.have.callCount(0)
  })
})

function パネルを表示する(overrides: Partial<ComponentProps<typeof TimeRecorderPanel>> = {}) {
  render(<TimeRecorderPanel activeRecord={null} canOperate isStateUnconfirmed={false} toggleRecording={vi.fn()} {...overrides} />)
}
