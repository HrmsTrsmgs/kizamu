// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import {
  getTimeRecorderViewState,
  initialTimeRecorderState,
  timeRecorderReducer,
  type TimeRecorderAction,
  type TimeRecorderState,
} from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecorderState'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = presentedRecord(記録ID, 開始時刻)
const 終了済み記録 = presentedRecord(記録ID, 開始時刻, 終了時刻)

describe('timeRecorderReducer', () => {
  describe('プロジェクトの切り替え', () => {
    let プロジェクトA: Project

    beforeEach(() => {
      プロジェクトA = new Project('プロジェクトA')
    })

    it('タブからプロジェクトを選ぶと、そのプロジェクトが選択中になります', () => {
      const tested = timeRecorderReducer(initialTimeRecorderState, { type: 'projectSelected', project: プロジェクトA })

      tested.should.have.property('selectedProject', プロジェクトA)
    })

    it('記録中に別のプロジェクトへ切り替えて戻ると、元のプロジェクトで始めた記録が再び終了対象になります', () => {
      const プロジェクトB = new Project('プロジェクトB')
      let tested = プロジェクトで記録を開始した状態(プロジェクトA)

      tested = timeRecorderReducer(tested, {
        type: 'projectSelected',
        project: プロジェクトB,
      })

      getTimeRecorderViewState(tested).should.have.property('endTarget', null)

      tested = timeRecorderReducer(tested, {
        type: 'projectSelected',
        project: プロジェクトA,
      })

      getTimeRecorderViewState(tested).should.have.property('endTarget', 記録.record)
      tested.records.should.deep.equal([記録])
    })

    it('プロジェクトAとBで記録を開始してAに戻り終了すると、操作欄の表示対象はAの終了済み記録です', () => {
      const プロジェクトB = new Project('プロジェクトB')
      const Bの記録 = presentedRecord('Bの記録', timestamp('2026-08-01T10:00:00Z'))
      let tested = プロジェクトで記録を開始した状態(プロジェクトA)
      tested = timeRecorderReducer(tested, { type: 'projectSelected', project: プロジェクトB })
      tested = timeRecorderReducer(tested, { type: 'recordStarted', project: プロジェクトB, record: Bの記録 })
      tested = timeRecorderReducer(tested, { type: 'projectSelected', project: プロジェクトA })

      tested = timeRecorderReducer(tested, { type: 'recordEnded', project: プロジェクトA, record: 終了済み記録 })

      tested.should.have.property('displayedRecord', 終了済み記録)
    })

    it('プロジェクト未指定で記録を開始し、別のプロジェクトから未指定に戻ると、元の記録が再び終了対象になります', () => {
      let tested = timeRecorderReducer(initialTimeRecorderState, {
        type: 'recordStarted',
        project: undefined,
        record: 記録,
      })

      tested = timeRecorderReducer(tested, {
        type: 'projectSelected',
        project: プロジェクトA,
      })

      getTimeRecorderViewState(tested).should.have.property('endTarget', null)

      tested = timeRecorderReducer(tested, {
        type: 'projectSelected',
        project: undefined,
      })

      getTimeRecorderViewState(tested).should.have.property('endTarget', 記録.record)
      tested.records.should.deep.equal([記録])
    })

    describe('未指定とプロジェクトAの両方で記録中のとき', () => {
      const プロジェクトの記録ID = '019cdeac-b600-7000-8000-000000000002'
      let プロジェクトの記録: typeof 記録
      let tested: TimeRecorderState

      beforeEach(() => {
        プロジェクトの記録 = presentedRecord(プロジェクトの記録ID, 開始時刻)
        tested = timeRecorderReducer(initialTimeRecorderState, { type: 'recordStarted', project: undefined, record: 記録 })
        tested = timeRecorderReducer(tested, { type: 'projectSelected', project: プロジェクトA })
        tested = timeRecorderReducer(tested, { type: 'recordStarted', project: プロジェクトA, record: プロジェクトの記録 })
      })

      it('プロジェクトAを表示中に再取得した一覧から未指定の記録が消えると、未指定に戻っても終了対象はありません', () => {
        tested = timeRecorderReducer(tested, { type: 'recordsLoaded', records: [プロジェクトの記録] })
        tested = timeRecorderReducer(tested, { type: 'projectSelected', project: undefined })

        getTimeRecorderViewState(tested).should.have.property('endTarget', null)
      })

      it('プロジェクトの記録を終了しても未指定の記録は記録中のままです', () => {
        const 終了済みのプロジェクトの記録 = presentedRecord(プロジェクトの記録ID, 開始時刻, 終了時刻)

        tested = timeRecorderReducer(tested, { type: 'recordEnded', project: プロジェクトA, record: 終了済みのプロジェクトの記録 })
        tested = timeRecorderReducer(tested, { type: 'projectSelected', project: undefined })

        getTimeRecorderViewState(tested).should.have.property('endTarget', 記録.record)
        tested.records.should.deep.equal([記録, 終了済みのプロジェクトの記録])
      })

      it('未指定の記録を終了してもプロジェクトの記録は記録中のままです', () => {
        tested = timeRecorderReducer(tested, { type: 'projectSelected', project: undefined })
        tested = timeRecorderReducer(tested, { type: 'recordEnded', project: undefined, record: 終了済み記録 })
        tested = timeRecorderReducer(tested, { type: 'projectSelected', project: プロジェクトA })

        getTimeRecorderViewState(tested).should.have.property('endTarget', プロジェクトの記録.record)
        tested.records.should.deep.equal([終了済み記録, プロジェクトの記録])
      })
    })

    function プロジェクトで記録を開始した状態(project: Project) {
      const selected = timeRecorderReducer(initialTimeRecorderState, { type: 'projectSelected', project })

      return timeRecorderReducer(selected, { type: 'recordStarted', project, record: 記録 })
    }
  })

  it('取得した一覧に記録中の作業があると、その一覧を保持し、記録中の作業を終了対象にします', () => {
    const tested = timeRecorderReducer(initialTimeRecorderState, {
      type: 'recordsLoaded',
      records: [記録],
    })

    getTimeRecorderViewState(tested).should.toStrictEqual({
      records: [記録],
      endTarget: 記録.record,
      displayedRecord: null,
    })
  })

  describe('一覧取得前に終了対象があるとき', () => {
    let 取得前の状態: TimeRecorderState

    beforeEach(() => {
      取得前の状態 = timeRecorderReducer(initialTimeRecorderState, { type: 'recordsLoaded', records: [記録] })
    })

    it('取得した一覧の記録がすべて終了済みなら、以前の終了対象を解除します', () => {
      const tested = timeRecorderReducer(取得前の状態, {
        type: 'recordsLoaded',
        records: [終了済み記録],
      })

      getTimeRecorderViewState(tested).should.have.property('endTarget', null)
    })

    it('一覧の取得中に終了対象の記録中と終了済みの更新が順に届くと、一覧では終了済みになり、終了対象のIDは変わりません', () => {
      const 別の記録中の記録 = presentedRecord('別の記録', 開始時刻)

      const tested = timeRecorderReducer(取得前の状態, {
        type: 'recordsLoaded',
        records: [別の記録中の記録, 記録],
        updatedRecords: [記録, 終了済み記録],
      })

      tested.records.should.toStrictEqual([別の記録中の記録, 終了済み記録])
      getTimeRecorderViewState(tested).should.have.property('endTarget', 記録.record)
    })

    it('直前の終了対象には終了の更新だけが届いた場合、更新後の一覧で最初の記録中の作業が終了対象になります', () => {
      const 先の記録 = presentedRecord('先の記録', 開始時刻)
      const 次の記録 = presentedRecord('次の記録', 開始時刻)

      const tested = timeRecorderReducer(取得前の状態, {
        type: 'recordsLoaded',
        records: [記録, 先の記録, 次の記録],
        updatedRecords: [終了済み記録],
      })

      getTimeRecorderViewState(tested).should.have.property('endTarget', 先の記録.record)
    })
  })

  describe('取得した一覧に同じIDの記録が複数あるとき', () => {
    const 変更しない記録 = presentedRecord('保存済み', 開始時刻, 終了時刻)
    const 別表記の開始時刻 = timestamp('2026-08-01T18:00:00.0000000+09:00')
    const 最後の更新 = presentedRecord(記録ID, 別表記の開始時刻, 終了時刻)

    const 一覧取得 = {
      type: 'recordsLoaded',
      records: [記録, 変更しない記録, 記録],
      updatedRecords: [記録, 最後の更新],
    } satisfies TimeRecorderAction

    it('一覧の各位置を保ち同じIDの記録だけを最後に受け取った記録で置き換えます', () => {
      const tested = timeRecorderReducer(initialTimeRecorderState, 一覧取得)

      tested.records.should.toStrictEqual([最後の更新, 変更しない記録, 最後の更新])
      tested.records[0].should.equal(最後の更新)
      tested.records[1].should.equal(変更しない記録)
      tested.records[2].should.equal(最後の更新)
    })

    it('置き換えた記録の開始時刻は最後の更新のISO表記を保持します', () => {
      const tested = timeRecorderReducer(initialTimeRecorderState, 一覧取得)

      tested.records[0].isoText.startedAt.should.equal(別表記の開始時刻.isoText)
    })
  })

  it('取得した一覧にない記録は、一覧取得中の更新に最初に現れた順に一度ずつ追加します', () => {
    const 過去の記録 = presentedRecord('保存済み', 開始時刻, 終了時刻)
    const 別の記録 = presentedRecord('別の記録', 開始時刻)
    const 次の記録 = presentedRecord('次の記録', 開始時刻)

    const tested = timeRecorderReducer(initialTimeRecorderState, {
      type: 'recordsLoaded',
      records: [過去の記録],
      updatedRecords: [記録, 別の記録, 記録, 次の記録, 終了済み記録, 終了済み記録],
    })

    tested.records.should.toStrictEqual([過去の記録, 終了済み記録, 別の記録, 次の記録])
    tested.records[1].should.equal(終了済み記録)
  })

  it('記録を開始すると、新しい記録が一覧に加わり、操作欄の表示対象と終了対象になります', () => {
    const state: TimeRecorderState = {
      ...initialTimeRecorderState,
      displayedRecord: 終了済み記録,
    }

    const tested = timeRecorderReducer(state, {
      type: 'recordStarted',
      project: undefined,
      record: 記録,
    })

    getTimeRecorderViewState(tested).should.toStrictEqual({
      records: [記録],
      endTarget: 記録.record,
      displayedRecord: 記録,
    })
  })

  it('再び記録を開始すると、前回の終了済み記録を一覧に残し、操作欄には今回の記録を表示します', () => {
    const 次の開始時刻 = timestamp('2026-08-01T11:00:00Z')
    const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
    const 次の記録 = presentedRecord(次の記録ID, 次の開始時刻)
    const 前回を終了した状態 = {
      ...initialTimeRecorderState,
      records: [終了済み記録],
      displayedRecord: 終了済み記録,
    }

    const tested = timeRecorderReducer(前回を終了した状態, { type: 'recordStarted', project: undefined, record: 次の記録 })

    getTimeRecorderViewState(tested).should.toStrictEqual({
      records: [終了済み記録, 次の記録],
      endTarget: 次の記録.record,
      displayedRecord: 次の記録,
    })
  })

  describe('別のプロジェクトを表示中に未指定で開始した記録の応答が届くとき', () => {
    const 表示中の状態 = {
      ...initialTimeRecorderState,
      selectedProject: new Project('プロジェクトA'),
      records: [終了済み記録],
      displayedRecord: 終了済み記録,
    }
    const 未指定の記録 = presentedRecord('未指定の記録', timestamp('2026-08-01T11:00:00Z'))

    it('未指定で開始した記録の応答が別のプロジェクトを表示中に届いても、その記録は共有の一覧に加わります', () => {
      const tested = timeRecorderReducer(表示中の状態, { type: 'recordStarted', project: undefined, record: 未指定の記録 })

      tested.records.should.toStrictEqual([終了済み記録, 未指定の記録])
    })

    it('開始応答が遅れても表示中のプロジェクトの操作欄は変わらず、未指定に戻ると開始した記録が終了対象になります', () => {
      const tested = timeRecorderReducer(表示中の状態, { type: 'recordStarted', project: undefined, record: 未指定の記録 })

      tested.should.have.property('selectedProject', 表示中の状態.selectedProject)
      getTimeRecorderViewState(tested).should.have.property('endTarget', null)
      tested.should.have.property('displayedRecord', 終了済み記録)

      const 未指定の状態 = timeRecorderReducer(tested, { type: 'projectSelected', project: undefined })
      getTimeRecorderViewState(未指定の状態).should.have.property('endTarget', 未指定の記録.record)
    })
  })

  it('記録を終了すると、一覧と操作欄の記録が終了済みに変わり、終了対象を解除します', () => {
    const state = timeRecorderReducer(initialTimeRecorderState, { type: 'recordStarted', project: undefined, record: 記録 })

    const tested = timeRecorderReducer(state, {
      type: 'recordEnded',
      project: undefined,
      record: 終了済み記録,
    })

    getTimeRecorderViewState(tested).should.toStrictEqual({
      records: [終了済み記録],
      endTarget: null,
      displayedRecord: 終了済み記録,
    })
  })
})
