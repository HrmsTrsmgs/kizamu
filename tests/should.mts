import { should as enableShould, type Assertion } from 'vitest'

/** テストから任意の値を起点にVitestのアサーションを書けるようにします。 */
declare global {
  /** should を有効にしたテスト環境で各オブジェクトが持つ検証用の型宣言です。 */
  interface Object {
    /** この値を検証対象にしたVitestのアサーションです。 */
    should: Assertion<unknown>
  }
}

/** 通常のテストに should の記法を導入し、null などの値の検証にも使える入口を公開します。 */
export const should = enableShould()
