import type { Project } from 'kizamu-domain-typescript'
import { TimeRecordLoadTracker } from './timeRecordLoadTracker'
import type { TimeRecordViewData } from './timeRecordViewData'
import type { TimeRecordGateway } from './timeRecordGateway'
import {
  getTimeRecorderControlsViewData,
  initialTimeRecorderOperationViewState,
  timeRecorderOperationReducer,
  type TimeRecorderOperationViewAction,
} from './timeRecorderOperationViewState'
import {
  getTimeRecorderViewState,
  initialTimeRecorderViewState,
  timeRecorderReducer,
  type TimeRecorderViewAction,
} from './timeRecorderViewState'

type TimeRecordGatewayBinding = {
  service: TimeRecordGateway
  loadTracker: TimeRecordLoadTracker
  loadVersion: number
}

/** 記録画面の状態と操作を管理し、接続中の記録サービスによる更新を購読者へ通知します。 */
export class TimeRecorderViewModel {
  private binding?: TimeRecordGatewayBinding
  private records = initialTimeRecorderViewState
  private operation = initialTimeRecorderOperationViewState
  private readonly listeners = new Set<() => void>()
  private snapshot = this.view()

  getSnapshot = () => this.snapshot

  subscribe = (listener: () => void) => {
    this.listeners.add(listener)
    return () => { this.listeners.delete(listener) }
  }

  connect(service: TimeRecordGateway) {
    if (this.binding) this.binding.service = service
    else this.binding = { service, loadTracker: new TimeRecordLoadTracker(), loadVersion: 0 }
  }

  close() {
    if (!this.binding) return
    this.binding = undefined
    this.update({ type: 'sessionEnded' }, 'sessionEnded')
  }

  selectProject = (project: Project | undefined) => {
    this.update({ type: 'projectSelected', project })
  }

  loadTimeRecords() {
    const binding = this.binding
    return binding ? this.load(binding, binding.service) : Promise.resolve()
  }

  reloadTimeRecords = () => {
    const binding = this.binding
    if (!binding || !this.snapshot.controls.canReload) return Promise.resolve()
    return this.runOperation(binding, () => this.load(binding, binding.service))
  }

  toggleRecording = () => this.snapshot.isRecording ? this.endTimeRecord() : this.startTimeRecord()

  startTimeRecord = () => {
    const binding = this.binding
    if (!binding || this.snapshot.isRecording || !this.snapshot.controls.canChangeRecord) return Promise.resolve()
    const { selectedProject } = this.records
    return this.changeTimeRecord(
      binding,
      service => service.startTimeRecord(),
      record => ({ type: 'recordStarted', record, project: selectedProject }),
    )
  }

  endTimeRecord = () => {
    const binding = this.binding
    const { selectedProject, endTarget } = this.snapshot.state
    if (!binding || !endTarget || !this.snapshot.controls.canChangeRecord) return Promise.resolve()
    return this.changeTimeRecord(
      binding,
      service => service.endTimeRecord(endTarget),
      record => ({ type: 'recordEnded', record, project: selectedProject }),
    )
  }

  private async load(binding: TimeRecordGatewayBinding, service: TimeRecordGateway) {
    const version = binding.loadVersion
    const load = binding.loadTracker.start()
    try {
      const records = await service.getTimeRecords()
      if (binding !== this.binding || version !== binding.loadVersion) return
      this.update({ type: 'recordsLoaded', records, updatedRecords: load.updatedRecords }, 'recordsConfirmed')
    } finally {
      load.finish()
    }
  }

  private changeTimeRecord(
    binding: TimeRecordGatewayBinding,
    request: (service: TimeRecordGateway) => Promise<TimeRecordViewData>,
    toAction: (record: TimeRecordViewData) => TimeRecorderViewAction,
  ) {
    const { service } = binding
    return this.runOperation(binding, async () => {
      try {
        const record = await request(service)
        if (binding !== this.binding) return
        binding.loadTracker.recordUpdate(record)
        this.update(toAction(record))
      } catch (error) {
        if (binding === this.binding) await this.reloadAfterChangeFailure(binding, service)
        throw error
      }
    })
  }

  private async reloadAfterChangeFailure(binding: TimeRecordGatewayBinding, service: TimeRecordGateway) {
    binding.loadVersion++
    try {
      await this.load(binding, service)
    } catch (error) {
      if (binding === this.binding) this.update('recordsUnconfirmed')
      throw error
    }
  }

  private runOperation(binding: TimeRecordGatewayBinding, operation: () => Promise<void>) {
    this.update('operationStarted')
    const completion = operation()
    // The view observes the outcome while callers receive the original rejection.
    void completion.then(
      () => { if (binding === this.binding) this.update('operationSucceeded') },
      () => { if (binding === this.binding) this.update('operationFailed') },
    )
    return completion
  }

  private update(...actions: (TimeRecorderViewAction | TimeRecorderOperationViewAction)[]) {
    for (const action of actions) {
      if (typeof action === 'string') this.operation = timeRecorderOperationReducer(this.operation, action)
      else this.records = timeRecorderReducer(this.records, action)
    }
    this.snapshot = this.view()
    for (const listener of this.listeners) listener()
  }

  private view() {
    const state = getTimeRecorderViewState(this.records)
    return {
      state,
      isRecording: state.endTarget !== null,
      isBusy: this.operation.isBusy,
      isStateUnconfirmed: this.operation.isStateUnconfirmed,
      controls: getTimeRecorderControlsViewData(this.operation),
    }
  }
}
