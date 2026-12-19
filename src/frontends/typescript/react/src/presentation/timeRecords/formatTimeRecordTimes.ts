import type { Temporal } from 'temporal-polyfill'
import type { TimeRecord } from 'kizamu-domain-typescript'

/** 作業記録の日時を日本時間の年月日と24時間制の時分で表す書式。 */
const dateTimeFormatter = new Intl.DateTimeFormat('ja-JP', {
  timeZone: 'Asia/Tokyo',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
})

/**
 * 開始・終了の日本時間表記と、時間・分単位の作業時間を返します。進行中は asOf を計算の基準にします。
 * @param record 処理の対象となる一件の時間記録。
 * @param asOf 記録中の経過時間を計算する基準時刻。
 */
export function formatTimeRecordTimes(record: TimeRecord, asOf: Temporal.Instant) {
  /** 表示する日時点。終了時刻がない場合は終了の表示文字列も null にします。 */
  const { startedAt, endedAt } = record
  /** 終了済みなら終了時点、進行中なら表示基準時点までの作業時間。 */
  const duration = record.durationAt(asOf)

  return {
    /** 一覧や記録パネルに表示する開始日時。 */
    startedAtText: dateTimeFormatter.format(startedAt.epochMilliseconds),
    /** 表示用の終了日時。記録中は null。 */
    endedAtText: endedAt ? dateTimeFormatter.format(endedAt.epochMilliseconds) : null,
    /** 完了した分までを時間と分で表す経過時間。 */
    durationText: formatDurationHoursAndMinutes(duration),
  }
}

/**
 * 時間と分のフィールドを表示し、秒以下は省略します。単位の換算は行いません。
 * @param duration 必要に応じて呼び出し元で時間と分に揃えた期間。
 * @returns 時間と分の表示文字列。
 */
export function formatDurationHoursAndMinutes(duration: Temporal.Duration) {
  return `${duration.hours}時間${duration.minutes}分`
}

/**
 * 同じ区間の記録に均等に割り当てる割合を百分率に換算し、四捨五入した整数に「%」を付けて表示します。
 * @param concurrentCount 同じ区間で並行している記録数。正の整数を指定します。
 * @returns 按分割合の表示文字列。
 */
export function formatApportionedPercentage(concurrentCount: number): string {
  return `${Math.round(100 / concurrentCount)}%`
}
