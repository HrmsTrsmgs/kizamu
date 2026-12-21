import { TimeRecordApportionment, type Project, type TimeRecord, type TimeRecordApportionmentResult } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { TimeRecordGateway } from './timeRecordGateway'

/** 記録操作の可否と、失敗時に画面が示す案内を決める通信状態。 */
type RecorderStatus = 'notLoaded' | 'busy' | 'ready' | 'stateUnconfirmed' | 'authenticationRequired'

/** 記録一覧と操作の進行状況を管理し、変更を購読者へ通知します。 */
export class TimeRecorderViewModel {
  /** 初回取得の重複や、状態が未確定な間の開始・終了を防ぐ現在の状態。 */
  private status: RecorderStatus = 'notLoaded'
  /** 状態が更新された後に呼ぶ、現在登録中の通知先。 */
  private readonly listeners = new Set<() => void>()
  /** 次の更新までは同じ参照を購読者へ返す表示状態。 */
  private snapshot = this.view([])

  /**
   * 初回の一覧取得が完了するまで記録操作を保留した状態で開始します。
   * @param service このセッションの記録を取得・開始・終了する通信先。
   */
  constructor(private readonly service: TimeRecordGateway) {}

  /** 現在の表示状態を返します。変更が通知されるまで同じ参照を保ちます。 */
  getSnapshot = () => this.snapshot

  /** 状態変更の通知先を登録し、その購読を解除する関数を返します。 */
  subscribe = (
    /** 記録画面の状態が更新されたときの通知先。 */
    listener: () => void
  ) => {
    this.listeners.add(listener)
    return () => { this.listeners.delete(listener) }
  }

  /**
   * 指定したプロジェクトに属する記録を取得します。
   * @param project 表示する記録の所属先。undefined は未指定の一覧を表します。
   */
  recordsFor(project: Project | undefined): readonly TimeRecord[] {
    return this.snapshot.records.filter(
      /** @param record 選んだプロジェクトに属するか照合する記録。 */
      record => record.project?.id === project?.id)
  }

  /**
   * 指定した所属の進行中の記録を返します。記録中でない場合は null を返します。
   * @param project 記録を探す所属先。undefined は所属未指定を表します。
   */
  activeRecordFor(project: Project | undefined): TimeRecord | null {
    return this.findActiveRecord(this.recordsFor(project))
  }

  /**
   * 全プロジェクトの終了済み記録を対象に按分し、指定した記録の実質時間を返します。
   * @param record 実質時間を取得する記録。
   * @returns 按分された実質時間。進行中の記録を含め、按分結果がない場合は null。
   */
  apportionedDurationFor(record: TimeRecord): Temporal.Duration | null {
    return this.calculateCompletedApportionments()
      .find(allocation => allocation.record.id === record.id)?.duration ?? null
  }

  /**
   * 記録中の記録には null を返し、終了済みの指定記録の時間帯を時系列で返します。
   * @param record 一覧に含まれる対象記録。
   * @returns 指定記録に対応する時間帯。指定記録が記録中なら null。
   * @throws {TypeError} 指定記録が終了済みで、一覧が空、または指定記録と同じ ID の終了済み記録が一覧にない場合。
   */
  apportionedPeriodsFor(record: TimeRecord): TimeRecordApportionmentResult['periods'] | null {
    if (record.isRecording) return null
    return this.calculateCompletedApportionments()
      .filter(allocation => allocation.record.id === record.id)[0].periods
  }

  /** 現在の終了済み記録を対象に、重複時間を按分します。
   * @returns 終了済み記録ごとの按分結果。
   */
  private calculateCompletedApportionments(): readonly TimeRecordApportionmentResult[] {
    return TimeRecordApportionment.calculate(this.snapshot.records.filter(current => !current.isRecording))
  }

  /** セッションの最初の一度だけ記録一覧を取得します。 */
  async loadTimeRecords() {
    if (this.status !== 'notLoaded') return
    await this.runOperation(() => this.service.getTimeRecords())
  }

  /**
   * 指定したプロジェクトの記録開始を要求します。
   * @param project 記録を開始する所属先。
   */
  startRecordingFor(project: Project): Promise<void> {
    if (!this.snapshot.canOperate) return Promise.resolve()

    const { records } = this.snapshot
    return this.runOperation(() => this.startRecording(records, project))
  }

  /**
   * 指定した記録の終了を要求します。
   * @param record 画面が保持している進行中の記録。
   */
  endRecording(record: TimeRecord): Promise<void> {
    if (!this.snapshot.canOperate) return Promise.resolve()

    const { records } = this.snapshot
    return this.runOperation(async () => {
      /** 終了が確定した記録。 */
      const ended = await this.service.endTimeRecord(record)
      return records.map(
        /** @param current 一覧内で終了結果と置き換える記録。 */
        current => current.id === ended.id ? ended : current)
    })
  }

  /** 記録中なら終了し、待機中なら開始します。 */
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

  /** 指定した一覧に開始応答を追加します。 */
  private async startRecording(
    records: readonly TimeRecord[],
    ...selection: [] | [Project]
  ) {
    return [...records, await this.service.startTimeRecord(...selection)]
  }

  /**
   * 応答待ちの間は操作を止め、成功時だけ一覧を更新します。失敗時は再認証と状態未確認を区別します。
   * @param request 操作を行い、成功時に画面へ反映する記録一覧を返す関数。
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
   * 新しい状態から表示を確定した後に、購読中の各通知先を呼びます。
   * @param status 今回の更新で画面に反映する記録操作の状態。
   * @param records 表示に反映する時間記録の一覧。
   */
  private update(status: RecorderStatus, records = this.snapshot.records) {
    this.status = status
    this.snapshot = this.view(records)
    for (const
      /** スナップショットの更新を知らせる購読者。 */
      listener of this.listeners) listener()
  }

  /**
   * 確定済みの記録一覧と通信状態を、表示と操作可否に変換します。
   * @param records 表示に反映する時間記録の一覧。
   */
  private view(records: readonly TimeRecord[]) {
    /** 一覧内で最初に見つかった進行中の記録。該当がなければ null。 */
    const activeRecord = this.findActiveRecord(records)
    return {
      /** この時点の記録一覧。 */
      records,
      /** 現在記録中の一件。記録中の項目がなければ null。 */
      activeRecord,
      /** 記録の開始または終了を受け付けられるときに真。 */
      canOperate: this.status === 'ready',
      /** 記録の状態をサーバーに確認できなかったときに真。 */
      isStateUnconfirmed: this.status === 'stateUnconfirmed',
      /** 記録操作を続けるために再認証が必要なときに真。 */
      isAuthenticationRequired: this.status === 'authenticationRequired',
    }
  }

  /** 渡された一覧から最初の進行中の記録を選びます。 */
  private findActiveRecord(records: readonly TimeRecord[]): TimeRecord | null {
    return records.find(record => record.isRecording) ?? null
  }
}
