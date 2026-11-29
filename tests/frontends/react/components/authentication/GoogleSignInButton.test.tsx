import { render, screen } from '@testing-library/react'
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

it('同じプロパティで再描画してもGoogleログインボタンを描画し直しません', () => {
  const renderGoogleButton = vi.fn<RenderGoogleButton>()
  const onCredential = vi.fn<(token: string) => void>()
  const { rerender } = render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={onCredential} />)

  rerender(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={onCredential} />)

  renderGoogleButton.should.have.callCount(1)
})

it('Googleログインボタンを取り外すと描画先の子要素を削除します', () => {
  const renderGoogleButton = vi.fn<RenderGoogleButton>(container => {
    container.append(document.createElement('button'))
  })
  const { unmount } = render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={() => {}} />)

  unmount()

  renderGoogleButton.mock.calls[0][0].children.should.have.length(0)
})

it('Googleログインボタンの描画に失敗すると失敗とページ再読み込みを案内します', () => {
  const renderGoogleButton: RenderGoogleButton = () => { throw new Error('Google SDK unavailable') }

  render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={() => {}} />)

  screen.getByRole('alert').should.toHaveTextContent('Googleのログインが利用できません。ページを再読み込みしてください。')
})
