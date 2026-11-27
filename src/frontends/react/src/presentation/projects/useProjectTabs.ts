import { useReducer } from 'react'
import { initialProjectTabsViewState, projectTabsReducer } from './projectTabsReducer'

export function useProjectTabs() {
  const [state, dispatch] = useReducer(projectTabsReducer, initialProjectTabsViewState)

  return {
    projects: state.projects,
    registration: {
      ...state.registration,
      open: () => dispatch({ type: 'dialogOpened' }),
      changeName: (name: string) => dispatch({ type: 'projectNameChanged', name }),
      cancel: () => dispatch({ type: 'dialogCancelled' }),
      register: () => dispatch({ type: 'projectRegistered' }),
    },
    reset: () => dispatch({ type: 'signedOut' }),
  }
}
