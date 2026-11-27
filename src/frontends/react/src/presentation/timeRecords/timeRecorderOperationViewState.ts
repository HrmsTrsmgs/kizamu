type TimeRecorderOperationViewState = Readonly<{
  isBusy: boolean
  isStateUnconfirmed: boolean
  hasFailed: boolean
}>

export type TimeRecorderOperationViewAction =
  | 'operationStarted'
  | 'operationSucceeded'
  | 'operationFailed'
  | 'recordsConfirmed'
  | 'recordsUnconfirmed'
  | 'sessionEnded'

export type TimeRecorderControlsViewData = Readonly<{
  canChangeRecord: boolean
  canReload: boolean
  notice: 'stateUnconfirmed' | 'operationFailed' | null
}>

export const initialTimeRecorderOperationViewState: TimeRecorderOperationViewState = {
  isBusy: false,
  isStateUnconfirmed: false,
  hasFailed: false,
}

export function timeRecorderOperationReducer(state: TimeRecorderOperationViewState, action: TimeRecorderOperationViewAction): TimeRecorderOperationViewState {
  switch (action) {
    case 'sessionEnded':
      return initialTimeRecorderOperationViewState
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

export function getTimeRecorderControlsViewData(state: TimeRecorderOperationViewState): TimeRecorderControlsViewData {
  const canReload = !state.isBusy
  return {
    canChangeRecord: canReload && !state.isStateUnconfirmed,
    canReload,
    notice: state.isStateUnconfirmed ? 'stateUnconfirmed' : state.hasFailed ? 'operationFailed' : null,
  }
}
