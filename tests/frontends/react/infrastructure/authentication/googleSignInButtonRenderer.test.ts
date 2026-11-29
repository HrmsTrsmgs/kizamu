import { afterEach, beforeEach, describe, it, vi } from 'vitest'
import { renderGoogleButton } from 'kizamu-web-ui'
import { renderGoogleButton as tested } from '../../../../../src/frontends/react/src/infrastructure/authentication/googleSignInButtonRenderer'

vi.mock('kizamu-web-ui', () => ({ renderGoogleButton: vi.fn() }))

describe('ReactからのGoogleログインボタンの描画', () => {
  let container: HTMLDivElement
  const onCredential = vi.fn<(token: string) => void>()

  beforeEach(() => {
    vi.clearAllMocks()
    container = document.createElement('div')
  })

  afterEach(() => vi.unstubAllEnvs())

  it.each([
    { name: '設定されたクライアントIDを渡します', clientId: 'test-client', expectedClientId: 'test-client' },
    { name: 'クライアントIDが未設定なら空文字列を渡します', clientId: undefined, expectedClientId: '' },
  ])('$name', ({ clientId, expectedClientId }) => {
    vi.stubEnv('VITE_GOOGLE_CLIENT_ID', clientId)

    tested(container, onCredential)

    renderGoogleButton.should.have.been.calledOnceWith(container, expectedClientId, onCredential, { clearExisting: true })
  })
})
