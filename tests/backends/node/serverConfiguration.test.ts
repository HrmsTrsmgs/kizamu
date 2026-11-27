import { afterEach, beforeEach, test, vi } from 'vitest'

const { listen } = vi.hoisted(() => ({
  listen: vi.fn<(options: { host: string, port: number }) => Promise<string>>(),
}))

vi.mock('../../../src/backends/node/app.js', () => ({
  createApp: () => ({ listen }),
}))

beforeEach(() => {
  vi.resetModules()
  listen.mockReset()
  listen.mockResolvedValue('http://localhost')
  vi.spyOn(console, 'log').mockImplementation(() => {})
})

afterEach(() => {
  vi.unstubAllEnvs()
  vi.restoreAllMocks()
})

test.each([
  { condition: '未設定', port: undefined, expected: 5213 },
  { condition: '指定済み', port: '5313', expected: 5313 },
])('PORTが$conditionの場合にポート$expectedで待ち受けます', async ({ port, expected }) => {
  vi.stubEnv('PORT', port)

  await import('../../../src/backends/node/server.js')

  listen.mock.calls.should.toStrictEqual([[{ host: 'localhost', port: expected }]])
})
