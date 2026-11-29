import type { TimeRecord } from 'kizamu-domain-typescript'

// DB実装の利用側契約を示す未実装の宣言。
export class DatabaseTimeRecordState {
  // 未実装の利用側契約を示す引数。
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  constructor(_connectionString: string) {
    throw new Error('Not implemented')
  }

  // 未実装の利用側契約を示す引数。
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  add(_record: TimeRecord): void {
    throw new Error('Not implemented')
  }

  all(): readonly TimeRecord[] {
    throw new Error('Not implemented')
  }
}
