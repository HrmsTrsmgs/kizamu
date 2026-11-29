import { constants as HttpStatus } from 'node:http2'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { test } from 'vitest'
import { waitForListeningUrl } from './test/waitForListeningUrl.js'

test('Node版の業務APIを空きポートで起動すると、出力されたURLで正常性を確認できます', async () => {
  await withListeningServer(async (listeningUrl) => {
    const response = await fetch(`${listeningUrl}/api/health`, { signal: AbortSignal.timeout(3000) })

    response.status.should.equal(HttpStatus.HTTP_STATUS_OK)
  })
}, 10000)

test('待受アドレスに0.0.0.0を指定すると別のアドレスから業務APIに接続できます', async () => {
  await withListeningServer(async (listeningUrl) => {
    const port = new URL(listeningUrl).port
    const response = await fetch(`http://127.0.0.2:${port}/api/health`, { signal: AbortSignal.timeout(3000) })

    response.status.should.equal(HttpStatus.HTTP_STATUS_OK)
  }, '0.0.0.0')
}, 10000)

async function withListeningServer(verify: (listeningUrl: string) => Promise<void>, host?: string) {
  const serverEntry = fileURLToPath(new URL('../../../src/backends/node/dist/server.js', import.meta.url))
  const server = spawn(process.execPath, [serverEntry], {
    env: { ...process.env, HOST: host, PORT: '0' },
    stdio: ['ignore', 'pipe', 'pipe'],
    windowsHide: true,
  })
  const closed = new Promise<void>((resolve) => server.once('close', () => resolve()))
  try {
    const listeningUrl = await waitForListeningUrl(server)
    await verify(listeningUrl)
  } finally {
    if (server.exitCode === null && server.signalCode === null) server.kill()
    await closed
  }
}
