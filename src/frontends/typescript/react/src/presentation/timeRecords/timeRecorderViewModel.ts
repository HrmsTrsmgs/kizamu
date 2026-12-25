import type { Project, TimeRecord } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { TimeRecordGateway } from './timeRecordGateway'

/**
 * 記録操作の可否と、失敗時に画面が示す案内を決める通信状態。
 * notLoaded は初回取得前、busy は通信中、ready は一覧取得または記録操作に成功して操作可能な状態です。
 * stateUnconfirmed は直前の一覧を維持して操作を止める状態、authenticationRequired は再ログインが必要な状態です。
 */
type RecorderStatus = 'notLoaded' | 'busy' | 'ready' | 'stateUnconfirmed' | 'authenticationRequired'

/** 記録一覧と操作の進行状況を管理し、変更を購読者へ通知します。 */
export class TimeRecorderViewModel {
  /** 現在の記録操作の可否と案内内容を表す通信状態。 */
  private status: RecorderStatus = 'notLoaded'
  /** 状態が更新された後に呼ぶ、現在登録中の通知先。 */
  private readonly listeners = new Set<() => void>()
  /** 記録一覧と操作可否を含む現在の表示状態。 */
  private snapshot = this.view([])
  /** 元に戻す対象。元に戻す対象がなければ null です。 */
  private restorable: {
    /** 削除が確定した直近の記録。 */
    record: TimeRecord
    /** 記録が削除されたときの一覧内の位置。復元時にこの位置へ戻します。 */
    index: number
  } | null = null

  /**
   * 初回の一覧取得が完了するまで記録操作を保留した状態で開始します。
   * @param service このセッションの記録を取得・開始・終了・削除・復元する通信先。
   */
  constructor(private readonly service: TimeRecordGateway) {}

  /**
   * 現在の表示状態を取得します。次の状態更新までは同じ参照を保ちます。
   * @returns 通信中や状態未確認の場合も含む、現時点の表示状態のスナップショット。
   */
  getSnapshot = () => this.snapshot

  /**
   * 状態変更の通知先を現在の購読者に加えます。
   * @param listener 新しいスナップショットが確定するたびに呼ぶ通知先。
   * @returns 指定した通知先を購読者から取り除く関数。
   */
  subscribe = (
    listener: () => void
  ) => {
    this.listeners.add(listener)
    return () => { this.listeners.delete(listener) }
  }

  /**
   * 指定したプロジェクトに属する記録を取得します。
   * @param project 表示する記録の所属先。undefined または識別子が未設定のプロジェクトを指定した場合は、所属識別子がない記録を対象にします。
   * @returns 指定先の識別子と所属識別子が一致する記録を、元の一覧順で並べた配列。
   */
  recordsFor(project: Project | undefined): readonly TimeRecord[] {
    return this.snapshot.records.filter(
      /** @param record 選んだプロジェクトに属するか照合する記録。 */
      record => record.project?.id === project?.id)
  }

  /**
   * 指定した所属の進行中の記録を返します。記録中でない場合は null を返します。
   * @param project 記録を探す所属先。undefined または識別子が未設定のプロジェクトの場合は、所属識別子がない記録を対象にします。
   * @returns 指定した所属の一覧に含まれる最初の進行中の記録。存在しなければ null。
   */
  activeRecordFor(project: Project | undefined): TimeRecord | null {
    return this.findActiveRecord(this.recordsFor(project))
  }

  /**
   * セッションの最初の一度だけ記録一覧を取得します。
   * @returns 一覧取得と状態通知が完了する Promise。初回取得を開始した後は、通信中でも成功・失敗が確定した後でも再要求せずに完了します。
   */
  async loadTimeRecords() {
    if (this.status !== 'notLoaded') return
    await this.runOperation(() => this.service.getTimeRecords())
  }

  /**
   * 指定したプロジェクトの記録開始を要求します。開始が確定すると元に戻す対象をなくします。
   * @param project 記録を開始する所属先。
   * @returns 開始要求と表示状態の更新が完了する Promise。操作できない状態では要求せずに完了します。
   */
  startRecordingFor(project: Project): Promise<void> {
    if (!this.snapshot.canOperate) return Promise.resolve()

    const { records } = this.snapshot
    return this.runOperation(() => this.startRecording(records, project))
  }

  /**
   * 指定した記録の終了を要求します。終了が確定すると元に戻す対象をなくします。
   * @param record 画面が保持している進行中の記録。
   * @returns 終了要求と表示状態の更新が完了する Promise。操作できない状態では要求せずに完了します。
   */
  endRecording(record: TimeRecord): Promise<void> {
    if (!this.snapshot.canOperate) return Promise.resolve()

    const { records } = this.snapshot
    return this.runOperation(async () => {
      /** 終了が確定した記録。 */
      const ended = await this.service.endTimeRecord(record)
      this.restorable = null
      return records.map(
        /** @param current 一覧内で終了結果と置き換える記録。 */
        current => current.id === ended.id ? ended : current)
    })
  }

  /**
   * 操作可能なら記録中の作業を終了し、進行中の記録がなければ所属未指定の記録を開始します。開始または終了が確定すると元に戻す対象をなくします。
   * @returns 開始・終了要求と表示状態の更新が完了する Promise。操作できない状態では要求せずに完了します。
   */
  toggleRecording = async () => {
    /** この操作の開始前に確定していた記録一覧と、開始・終了を判断する状態。 */
    const { activeRecord, records, canOperate } = this.snapshot

    if (activeRecord) {
      await this.endRecording(activeRecord)
      return
    }

    if (!canOperate) return
    await this.runOperation(() => this.startRecording(records))
  }

  /**
   * 元に戻せる、直近に削除した記録を取得します。削除が確定していなければ、また元に戻した後や記録を開始・終了した後は null です。
   * @returns 元に戻せる記録。なければ null。
   */
  get restorableRecord(): TimeRecord | null {
    return this.restorable?.record ?? null
  }

  /**
   * 操作できる状態では指定した記録の削除を要求し、応答が確定した後に一覧から取り除きます。削除が確定すると、その記録を元に戻す対象として示します。操作できない状態では要求せずに完了します。
   * @param record 画面が保持している削除対象の記録。
   * @returns 削除要求と表示状態の更新が完了する Promise。要求が失敗した場合は一覧を変えずに状態へ反映します。操作できない状態では要求せずに完了します。
   */
  deleteRecord(record: TimeRecord): Promise<void> {
    if (!this.snapshot.canOperate) return Promise.resolve()

    const { records } = this.snapshot
    return this.runOperation(async () => {
      await this.service.deleteTimeRecord(record)
      this.restorable = { record, index: records.findIndex(current => current.id === record.id) }
      return records.filter(
        /** @param current 削除対象と照合する一覧内の記録。 */
        current => current.id !== record.id)
    })
  }

  /**
   * 操作できる状態で直近に削除した記録があれば、削除前の一覧の位置に戻します。復元に成功すると元に戻す対象をなくします。操作できない状態や対象がなければ要求せずに完了します。
   * @returns 復元要求と表示状態の更新が完了する Promise。要求が失敗した場合は一覧を変えずに状態へ反映します。要求しなかった場合は完了します。
   */
  restoreDeletedRecord(): Promise<void> {
    /** この操作の開始時点で元に戻す対象。 */
    const restorable = this.restorable
    if (!this.snapshot.canOperate || !restorable) return Promise.resolve()

    const { records } = this.snapshot
    return this.runOperation(async () => {
      /** 元に戻す記録と、戻し先の一覧内の位置。 */
      const { record, index } = restorable
      await this.service.restoreTimeRecord(record)
      this.restorable = null
      return [...records.slice(0, index), record, ...records.slice(index)]
    })
  }

  /**
   * 指定した所属で作業記録の開始を要求します。開始が確定すると、元に戻す対象をなくします。元の一覧と表示状態は変更しません。
   * @param records 開始要求の前に確定していた作業記録の一覧。
   * @param selection 新しい記録の所属を指定する引数。所属未指定の場合は引数なし、指定する場合はプロジェクト一件。
   * @returns 操作前の一覧順を保ち、末尾に開始した記録を含む新しい一覧を返す Promise。開始要求が失敗した場合はその例外で拒否されます。
   */
  private async startRecording(
    records: readonly TimeRecord[],
    ...selection: [] | [Project]
  ) {
    const started = await this.service.startTimeRecord(...selection)
    this.restorable = null
    return [...records, started]
  }

  /**
   * 応答待ちの間は操作を止め、成功時だけ一覧を更新します。通信失敗時は直前の一覧を保持し、再認証が必要な状態と結果を確認できない状態を区別して通知します。
   * @param request 操作を行い、成功時に画面へ反映する記録一覧を返す関数。
   * @returns 要求結果に応じた表示状態の更新と購読者への通知が完了する Promise。
   */
  private async runOperation(request: () => Promise<readonly TimeRecord[]>) {
    this.update('busy')
    try {
      this.update('ready', await request())
    } catch (
      /** 記録操作の失敗理由。認証の失効と状態を確認できない場合を区別する。 */
      error) {
      this.update(error instanceof AuthenticationRequiredError ? 'authenticationRequired' : 'stateUnconfirmed')
    }
  }

  /**
   * 表示状態を更新し、更新後の状態を購読者へ通知します。
   * @param status 今回の更新で画面に反映する記録操作の状態。
   * @param records 表示に反映する時間記録の一覧。省略時はそれまでの確定済み一覧を維持します。
   */
  private update(status: RecorderStatus, records = this.snapshot.records) {
    this.status = status
    this.snapshot = this.view(records)
    for (const
      /** スナップショットの更新を知らせる購読者。 */
      listener of this.listeners) listener()
  }

  /**
   * 指定した記録一覧に対する表示スナップショットを返します。現在の表示状態は変更しません。
   * @param records 表示に反映する時間記録の一覧。
   * @returns 現在の通信状態と記録一覧から確定した、記録画面の表示スナップショット。
   */
  private view(records: readonly TimeRecord[]) {
    /** 一覧内で最初に見つかった進行中の記録。該当がなければ null。 */
    const activeRecord = this.findActiveRecord(records)
    return {
      /** この時点の記録一覧。 */
      records,
      /** 現在記録中の一件。記録中の項目がなければ null。 */
      activeRecord,
      /** 記録の開始、終了、削除、復元を受け付けられるときに真。 */
      canOperate: this.status === 'ready',
      /** 記録の状態をサーバーに確認できなかったときに真。 */
      isStateUnconfirmed: this.status === 'stateUnconfirmed',
      /** 記録操作を続けるために再認証が必要なときに真。 */
      isAuthenticationRequired: this.status === 'authenticationRequired',
    }
  }

  /**
   * 渡された一覧から最初の進行中の記録を選びます。
   * @param records 進行中の記録を探す対象の作業記録一覧。
   * @returns 一覧内の最初の進行中の記録。該当がなければ null。
   */
  private findActiveRecord(records: readonly TimeRecord[]): TimeRecord | null {
    return records.find(record => record.isRecording) ?? null
  }
}
