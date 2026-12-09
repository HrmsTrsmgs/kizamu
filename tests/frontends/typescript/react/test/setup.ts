import '@testing-library/jest-dom/vitest'
import '../../../../should.mjs'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'

// JSDOM のノードはテストワーカーの Object.prototype を継承しないため、ノード側にも should を設定する。
if (typeof Node !== 'undefined') {
  Object.defineProperty(
    Node.prototype,
    'should',
    Object.getOwnPropertyDescriptors(Object.prototype).should,
  )
}

afterEach(cleanup)
