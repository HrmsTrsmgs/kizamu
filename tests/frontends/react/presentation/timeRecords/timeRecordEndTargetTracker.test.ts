// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import {
  assignEndTarget,
  findEndTarget,
  reconcileEndTargets,
  unassignEndTarget,
  type TimeRecordEndTargetViewState,
} from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordEndTargetTracker'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const プロジェクトA = new Project('プロジェクトA')
const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = presentedRecord('未指定の記録', 開始時刻)
const プロジェクトの記録 = presentedRecord('プロジェクトの記録', 開始時刻)
const 終了した記録 = presentedRecord(記録.record.id, 開始時刻, 終了時刻)
const 未割り当て: TimeRecordEndTargetViewState = new Map()

describe('timeRecordEndTargetTracker', () => {
  it('割り当てのないプロジェクトには終了対象がありません', () => {
    const tested = { endTarget: findEndTarget(未割り当て, プロジェクトA) }

    tested.should.have.property('endTarget', null)
  })

  it('終了対象を割り当てても元の割り当ては変更しません', () => {
    const tested = assignEndTarget(未割り当て, プロジェクトA, プロジェクトの記録.record)

    tested.should.toStrictEqual(new Map([[プロジェクトA, プロジェクトの記録.record]]))
    未割り当て.should.have.property('size', 0)
  })

  it('同じ名前の別のプロジェクトには終了対象を割り当てません', () => {
    const targets = assignEndTarget(未割り当て, プロジェクトA, プロジェクトの記録.record)
    const 同名の別プロジェクト = new Project(プロジェクトA.name)

    const tested = { endTarget: findEndTarget(targets, 同名の別プロジェクト) }

    tested.should.have.property('endTarget', null)
  })

  describe('プロジェクト指定と未指定の両方に終了対象があるとき', () => {
    let targets: TimeRecordEndTargetViewState

    beforeEach(() => {
      targets = assignEndTarget(assignEndTarget(未割り当て, undefined, 記録.record), プロジェクトA, プロジェクトの記録.record)
    })

    it('プロジェクトの終了対象を解除しても未指定の終了対象を残します', () => {
      const tested = unassignEndTarget(targets, プロジェクトA)

      tested.should.toStrictEqual(new Map([[undefined, 記録.record]]))
      targets.should.have.property('size', 2)
    })

    it.each([
      { 名称: '一覧にない', 一覧: [プロジェクトの記録] },
      { 名称: '終了済み', 一覧: [終了した記録, プロジェクトの記録] },
    ])('再取得で未指定の記録が$名称 場合は以前の終了対象の割り当てを解除します', ({ 一覧 }) => {
      const tested = reconcileEndTargets(targets, プロジェクトA, 一覧, [])

      tested.should.toStrictEqual(new Map([[プロジェクトA, プロジェクトの記録.record]]))
    })

    it('選択していないプロジェクトの未終了記録も取得した最新の記録へ更新します', () => {
      const 最新の記録 = presentedRecord(記録.record.id, timestamp('2026-08-01T09:01:00Z'))

      const tested = reconcileEndTargets(targets, プロジェクトA, [最新の記録, プロジェクトの記録], [])

      tested.should.toStrictEqual(new Map([
        [undefined, 最新の記録.record],
        [プロジェクトA, プロジェクトの記録.record],
      ]))
    })
  })

  it('一覧取得中に開始した記録は応答の先頭に別の未終了記録があっても終了対象になります', () => {
    const targets = assignEndTarget(未割り当て, undefined, 記録.record)

    const tested = reconcileEndTargets(targets, undefined, [プロジェクトの記録, 記録], [記録])

    tested.should.toStrictEqual(new Map([[undefined, 記録.record]]))
  })

  it('一覧の最初の割り当て可能な未終了記録を終了対象にします', () => {
    const targets = assignEndTarget(未割り当て, プロジェクトA, プロジェクトの記録.record)
    const 終了済みの履歴 = presentedRecord('履歴', 開始時刻, 終了時刻)
    const 後の記録 = presentedRecord('後の記録', 開始時刻)

    const tested = reconcileEndTargets(targets, undefined, [終了済みの履歴, プロジェクトの記録, 記録, 後の記録], [])

    tested.should.toStrictEqual(new Map([
      [プロジェクトA, プロジェクトの記録.record],
      [undefined, 記録.record],
    ]))
  })

  it('割り当て可能な未終了記録がなければ選択中の終了対象を解除します', () => {
    const targets = assignEndTarget(未割り当て, undefined, 記録.record)

    const tested = reconcileEndTargets(targets, undefined, [終了した記録], [])

    tested.should.have.property('size', 0)
  })
})
