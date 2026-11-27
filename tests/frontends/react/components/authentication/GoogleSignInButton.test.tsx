import { render } from '@testing-library/react'
import { it, vi } from 'vitest'
import GoogleSignInButton, { type RenderGoogleButton } from '../../../../../src/frontends/react/src/components/authentication/GoogleSignInButton'

it('StrictModeでGoogleログインボタンを取り付け直すと、取り外したボタンの認証結果は通知しません', () => {
  const callbacks: Array<(token: string) => void> = []
  const renderGoogleButton: RenderGoogleButton = (_, notify) => { callbacks.push(notify) }
  const onCredential = vi.fn<(token: string) => void>()

  render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={onCredential} />, { reactStrictMode: true })
  callbacks[0]('old-token')
  onCredential.should.have.callCount(0)
  callbacks[1]('current-token')

  onCredential.should.have.been.calledOnceWith('current-token')
})
