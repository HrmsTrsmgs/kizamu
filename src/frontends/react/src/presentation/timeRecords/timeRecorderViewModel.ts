import type { Project, TimeRecord } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { TimeRecordGateway } from './timeRecordGateway'

type RecorderStatus = 'notLoaded' | 'busy' | 'ready' | 'stateUnconfirmed' | 'authenticationRequired'

/** 記録一覧と操作の進行状況を管理し、変更を購読者へ通知します。 */
export class TimeRecorderViewModel {
  private status: RecorderStatus = 'notLoaded'
  private readonly listeners = new Set<() => void>()
  private snapshot = this.view([])

  constructor(private readonly service: TimeRecordGateway) {}

  getSnapshot = () => this.snapshot

  subscribe = (listener: () => void) => {
    this.listeners.add(listener)
    return () => { this.listeners.delete(listener) }
  }

  /** 指定したプロジェクトに属する記録を取得します。 */
  recordsFor(project: Project | undefined): readonly TimeRecord[] {
    return this.snapshot.records.filter(record => record.project?.id === project?.id)
  }

  /** セッションの最初の一度だけ記録一覧を取得します。 */
  async loadTimeRecords() {
    if (this.status !== 'notLoaded') return
    await this.runOperation(() => this.service.getTimeRecords())
  }

  /** 記録中なら終了し、待機中なら開始します。 */
  toggleRecording = async () => {
    const { activeRecord, records, canOperate } = this.snapshot
    if (!canOperate) return

    await this.runOperation(async () => {
      if (activeRecord) {
        const ended = await this.service.endTimeRecord(activeRecord)
        return records.map(record => record.id === ended.id ? ended : record)
      }

      return [...records, await this.service.startTimeRecord()]
    })
  }

  private async runOperation(request: () => Promise<readonly TimeRecord[]>) {
    this.update('busy')
    try {
      this.update('ready', await request())
    } catch (error) {
      this.update(error instanceof AuthenticationRequiredError ? 'authenticationRequired' : 'stateUnconfirmed')
    }
  }

  private update(status: RecorderStatus, records = this.snapshot.records) {
    this.status = status
    this.snapshot = this.view(records)
    for (const listener of this.listeners) listener()
  }

  private view(records: readonly TimeRecord[]) {
    const activeRecord = records.find(record => record.isRecording) ?? null
    return {
      records,
      activeRecord,
      canOperate: this.status === 'ready',
      isStateUnconfirmed: this.status === 'stateUnconfirmed',
      isAuthenticationRequired: this.status === 'authenticationRequired',
    }
  }
}
