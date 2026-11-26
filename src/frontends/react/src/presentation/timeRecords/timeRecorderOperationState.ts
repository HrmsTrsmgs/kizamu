type TimeRecorderOperationState = Readonly<{
  isBusy: boolean
  isStateUnconfirmed: boolean
  hasFailed: boolean
}>

export type TimeRecorderOperationAction = 'operationStarted' | 'operationSucceeded' | 'operationFailed' | 'recordsConfirmed' | 'recordsUnconfirmed' | 'sessionEnded'

export type TimeRecorderControls = Readonly<{
  canChangeRecord: boolean
  canReload: boolean
  notice: 'stateUnconfirmed' | 'operationFailed' | null
}>

export const initialTimeRecorderOperationState: TimeRecorderOperationState = {
  isBusy: false,
  isStateUnconfirmed: false,
  hasFailed: false,
}

export function timeRecorderOperationReducer(state: TimeRecorderOperationState, action: TimeRecorderOperationAction): TimeRecorderOperationState {
  switch (action) {
    case 'sessionEnded':
      return initialTimeRecorderOperationState
    case 'operationStarted':
      return { ...state, isBusy: true }
    case 'operationSucceeded':
      return { ...state, isBusy: false }
    case 'operationFailed':
      return { ...state, isBusy: false, hasFailed: true }
    case 'recordsConfirmed':
      return { ...state, isStateUnconfirmed: false }
    case 'recordsUnconfirmed':
      return { ...state, isStateUnconfirmed: true }
  }
}

export function getTimeRecorderControls(state: TimeRecorderOperationState): TimeRecorderControls {
  const canReload = !state.isBusy
  return {
    canChangeRecord: canReload && !state.isStateUnconfirmed,
    canReload,
    notice: state.isStateUnconfirmed ? 'stateUnconfirmed' : state.hasFailed ? 'operationFailed' : null,
  }
}
