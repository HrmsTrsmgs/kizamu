import type { Project } from 'kizamu-domain-typescript'
import { PendingTimeRecordLoads } from './pendingTimeRecordLoads'
import type { TimeRecordPresentation } from './timeRecordPresentation'
import type { TimeRecordService } from './timeRecordService'
import { getTimeRecorderControls, initialTimeRecorderOperationState, timeRecorderOperationReducer, type TimeRecorderOperationAction } from './timeRecorderOperationState'
import { getTimeRecorderViewState, initialTimeRecorderState, timeRecorderReducer, type TimeRecorderAction } from './timeRecorderState'

type Connection = {
  service: TimeRecordService
  pendingLoads: PendingTimeRecordLoads
  loadVersion: number
}

export class TimeRecorderSession {
  private connection?: Connection
  private records = initialTimeRecorderState
  private operation = initialTimeRecorderOperationState
  private readonly listeners = new Set<() => void>()
  private snapshot = this.view()

  getSnapshot = () => this.snapshot

  subscribe = (listener: () => void) => {
    this.listeners.add(listener)
    return () => { this.listeners.delete(listener) }
  }

  connect(service: TimeRecordService) {
    if (this.connection) this.connection.service = service
    else this.connection = { service, pendingLoads: new PendingTimeRecordLoads(), loadVersion: 0 }
  }

  close() {
    if (!this.connection) return
    this.connection = undefined
    this.update({ type: 'sessionEnded' }, 'sessionEnded')
  }

  selectProject = (project: Project | undefined) => {
    this.update({ type: 'projectSelected', project })
  }

  loadTimeRecords() {
    const connection = this.connection
    return connection ? this.load(connection, connection.service) : Promise.resolve()
  }

  reloadTimeRecords = () => {
    const connection = this.connection
    if (!connection) return Promise.resolve()
    return this.runOperation(connection, () => this.load(connection, connection.service))
  }

  toggleRecording = () => this.snapshot.isRecording ? this.endTimeRecord() : this.startTimeRecord()

  startTimeRecord = () => {
    const connection = this.connection
    if (!connection || this.snapshot.isRecording || this.operation.isStateUnconfirmed) return Promise.resolve()
    const { selectedProject } = this.records
    return this.changeTimeRecord(
      connection,
      service => service.startTimeRecord(),
      record => ({ type: 'recordStarted', record, project: selectedProject }),
    )
  }

  endTimeRecord = () => {
    const connection = this.connection
    const { selectedProject, endTarget } = this.snapshot.state
    if (!connection || !endTarget || this.operation.isStateUnconfirmed) return Promise.resolve()
    return this.changeTimeRecord(
      connection,
      service => service.endTimeRecord(endTarget),
      record => ({ type: 'recordEnded', record, project: selectedProject }),
    )
  }

  private async load(connection: Connection, service: TimeRecordService) {
    const version = connection.loadVersion
    const load = connection.pendingLoads.start()
    try {
      const records = await service.getTimeRecords()
      if (connection !== this.connection || version !== connection.loadVersion) return
      this.update({ type: 'recordsLoaded', records, updatedRecords: load.updatedRecords }, 'recordsConfirmed')
    } finally {
      load.finish()
    }
  }

  private changeTimeRecord(
    connection: Connection,
    request: (service: TimeRecordService) => Promise<TimeRecordPresentation>,
    toAction: (record: TimeRecordPresentation) => TimeRecorderAction,
  ) {
    const { service } = connection
    return this.runOperation(connection, async () => {
      try {
        const record = await request(service)
        if (connection !== this.connection) return
        connection.pendingLoads.recordUpdate(record)
        this.update(toAction(record))
      } catch (error) {
        if (connection === this.connection) await this.reloadAfterChangeFailure(connection, service)
        throw error
      }
    })
  }

  private async reloadAfterChangeFailure(connection: Connection, service: TimeRecordService) {
    connection.loadVersion++
    try {
      await this.load(connection, service)
    } catch (error) {
      if (connection === this.connection) this.update('recordsUnconfirmed')
      throw error
    }
  }

  private runOperation(connection: Connection, operation: () => Promise<void>) {
    if (this.operation.isBusy) return Promise.resolve()
    this.update('operationStarted')
    const completion = operation()
    // The view observes the outcome while callers receive the original rejection.
    void completion.then(
      () => { if (connection === this.connection) this.update('operationSucceeded') },
      () => { if (connection === this.connection) this.update('operationFailed') },
    )
    return completion
  }

  private update(...actions: (TimeRecorderAction | TimeRecorderOperationAction)[]) {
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
      controls: getTimeRecorderControls(this.operation),
    }
  }
}
