import type { Temporal } from 'temporal-polyfill'

/**
 * HTML の datetime 属性に書く UTC 文字列へ変換し、ミリ秒未満を切り捨てます。
 * @param instant 画面に表示する時間記録の絶対時刻。
 * @returns ミリ秒までを表す、datetime 属性用の UTC 文字列。
 */
export function formatHtmlDateTime(instant: Temporal.Instant) {
  return instant.toString({ smallestUnit: 'millisecond', roundingMode: 'floor' })
}
