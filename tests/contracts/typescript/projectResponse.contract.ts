import type { ProjectResponse } from '../../../src/api/typescript/apiContracts.js'

/**
 * 条件が true であることをコンパイル時に検証します。
 * @typeParam T 検証する条件。
 */
type Expect<T extends true> = T

/**
 * 指定された型が any かどうかを判定します。
 * @typeParam T 判定する型。
 */
type IsAny<T> = 0 extends (1 & T) ? true : false

/** プロジェクト応答の識別子が必須の文字列であることを検証します。 */
type ProjectResponseIdIsRequiredString = Expect<
  IsAny<ProjectResponse['id']> extends true ? false
    : ProjectResponse extends { id: string }
      ? string extends ProjectResponse['id'] ? true : false
      : false
>
