// @vitest-environment node
import { beforeEach, describe, it } from 'vitest'
import { initialRecordingSessionState, isAuthenticationRequired, recordingSessionReducer, type RecordingSession } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/recordingSessionReducer'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('recordingSessionReducer', () => {
  /** 最初にログインした利用者のセッション。 */
  let 初回のセッション: RecordingSession
  /** ログインし直した後に使う別の利用者のセッション。 */
  let 次のセッション: RecordingSession
  /** 最初のログインから操作を始める場合の状態。 */
  let loggedIn: typeof initialRecordingSessionState

  beforeEach(() => {
    初回のセッション = arrangeNewSession()
    次のセッション = arrangeNewSession()
    loggedIn = recordingSessionReducer(initialRecordingSessionState, { type: 'signedIn', session: 初回のセッション })
  })

  it('初期状態にはセッションも再ログインの案内もありません', () => {
    initialRecordingSessionState.should.have.property('session', undefined)
    isAuthenticationRequired(initialRecordingSessionState).should.equal(false)
  })

  it('認証結果を受け取るとそのセッションを保持します', () => {
    recordingSessionReducer(initialRecordingSessionState, { type: 'signedIn', session: 初回のセッション })
      .should.have.property('session', 初回のセッション)
  })

  it('ログイン済みでも認証結果を受け取ると新しく用意したセッションに差し替えます', () => {
    recordingSessionReducer(loggedIn, { type: 'signedIn', session: 次のセッション })
      .should.have.property('session', 次のセッション)
  })

  it('通常のログアウトではセッションを手放し再ログインは案内しません', () => {
    /** ログイン中の利用者が自らログアウトした状態。 */
    const tested = recordingSessionReducer(loggedIn, { type: 'signedOut' })

    tested.should.have.property('session', undefined)
    isAuthenticationRequired(tested).should.equal(false)
  })

  it('現在の記録サービスの認証切れはセッションを閉じて再ログインを案内します', () => {
    /** 現在の記録サービスから失効通知を受けた状態。 */
    const tested = recordingSessionReducer(loggedIn, { type: 'authenticationRequired', expiredSession: 初回のセッション.timeRecords })

    tested.should.have.property('session', undefined)
    isAuthenticationRequired(tested).should.equal(true)
  })

  it('セッションが閉じていても以前の記録サービスから失効通知を受けると再ログインを案内します', () => {
    /** ログアウトした直後に古い通知が届く場合の初期状態。 */
    const signedOut = recordingSessionReducer(loggedIn, { type: 'signedOut' })

    /** ログアウト済みの状態で過去の失効通知が反映された結果。 */
    const tested = recordingSessionReducer(signedOut, { type: 'authenticationRequired', expiredSession: 初回のセッション.timeRecords })

    tested.should.have.property('session', undefined)
    isAuthenticationRequired(tested).should.equal(true)
  })

  describe('別のセッションで再ログイン済みのとき', () => {
    /** 別の記録サービスを持つ利用者でログインし直した状態。 */
    let signedInAgain: typeof initialRecordingSessionState

    beforeEach(() => {
      signedInAgain = recordingSessionReducer(loggedIn, { type: 'signedIn', session: 次のセッション })
    })

    it('再ログイン後に以前の記録サービスから失効通知が届いても現在のセッションを保ちます', () => {
      /** 再ログイン後に以前の記録サービスから失効通知が届いた結果。 */
      const tested = recordingSessionReducer(signedInAgain, { type: 'authenticationRequired', expiredSession: 初回のセッション.timeRecords })

      tested.should.have.property('session', 次のセッション)
      isAuthenticationRequired(tested).should.equal(false)
    })

    it('以前の失効通知が再ログイン後に届いた場合は次のログアウト後に案内します', () => {
      /** 表示中のセッションは失効していないものの、再認証の通知が残っている状態。 */
      const notified = recordingSessionReducer(signedInAgain, { type: 'authenticationRequired', expiredSession: 初回のセッション.timeRecords })

      isAuthenticationRequired(recordingSessionReducer(notified, { type: 'signedOut' })).should.equal(true)
    })
  })

  it('以前の失効通知より後にログインすると案内の状態を解除します', () => {
    /** 最初の利用者の失効通知が新しいログインより前に届いた状態。 */
    const notified = recordingSessionReducer(loggedIn, { type: 'authenticationRequired', expiredSession: 初回のセッション.timeRecords })
    /** 再ログインして以前の失効通知を解除した状態。 */
    const tested = recordingSessionReducer(notified, { type: 'signedIn', session: 次のセッション })

    tested.should.have.property('session', 次のセッション)
    isAuthenticationRequired(recordingSessionReducer(tested, { type: 'signedOut' })).should.equal(false)
  })

  it('以前のログインと同じ記録サービスを使用する場合はそのサービスの認証切れで現在のセッションを閉じます', () => {
    /** プロジェクトサービスだけが変わり、記録サービスを共有しているログイン。 */
    const sameTimeRecords = {
      ...次のセッション,
      /** 失効通知と参照が一致する記録サービス。 */
      timeRecords: 初回のセッション.timeRecords
    }
    /** 記録サービスを共用する別セッションでログイン済みの状態。 */
    const signedInAgain = recordingSessionReducer(loggedIn, { type: 'signedIn', session: sameTimeRecords })

    /** 同じ記録サービスからの失効通知を反映した結果。 */
    const tested = recordingSessionReducer(signedInAgain, { type: 'authenticationRequired', expiredSession: 初回のセッション.timeRecords })

    tested.should.have.property('session', undefined)
    isAuthenticationRequired(tested).should.equal(true)
  })

  /**
   * 別のログインを表す、記録サービスとプロジェクトサービスの組を作ります。
   * @returns 一つのログインに対応する、独立した二つのサービスを持つセッション。
   */
  function arrangeNewSession(): RecordingSession {
    return { timeRecords: createTimeRecordGatewayStub(), projectGateway: createProjectGatewayStub() }
  }
})
