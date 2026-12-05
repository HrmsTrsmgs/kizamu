import { createApp } from './app.js'

/** このプロセスがHTTP要求を受け付ける業務API。 */
const app = createApp()
/** PORTの数値を待受に使い、未設定時は5213、0指定時はOS割り当てのポートを使います。 */
const port = Number(process.env.PORT ?? 5213)
/** 実際に待ち受けを開始したURL。呼び出し元が接続先を知るため標準出力に通知します。 */
const address = await app.listen({ host: process.env.HOST ?? 'localhost', port })

console.log(address)
