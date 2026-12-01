import { useEffect, useEffectEvent, useReducer, useRef } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { ProjectGateway } from './projectGateway'
import { initialProjectTabsViewState, projectTabsReducer } from './projectTabsReducer'

export function useProjectTabs(gateway: ProjectGateway) {
  const [state, dispatch] = useReducer(projectTabsReducer, initialProjectTabsViewState)
  const isRegistering = useRef(false)

  const loadProjects = useEffectEvent(() => {
    void gateway.getProjects().then(
      projects => dispatch({ type: 'projectsLoaded', projects }),
      error => dispatch({
        type: error instanceof AuthenticationRequiredError ? 'projectAuthenticationRequired' : 'projectsLoadFailed',
      }),
    )
  })

  useEffect(() => {
    loadProjects()
  }, [])

  return {
    projects: state.projects,
    isListUnconfirmed: state.isListUnconfirmed,
    selectedProject: state.selectedProject,
    selectProject: (project: Project | null) => dispatch({ type: 'projectSelected', project }),
    registration: {
      ...state.registration,
      open: () => dispatch({ type: 'dialogOpened' }),
      changeName: (name: string) => dispatch({ type: 'projectNameChanged', name }),
      cancel: () => dispatch({ type: 'dialogCancelled' }),
      register: async () => {
        if (isRegistering.current) return
        isRegistering.current = true
        let project: Project
        try {
          project = await gateway.registerProject(state.registration.projectName)
        } catch (error) {
          dispatch({ type: error instanceof AuthenticationRequiredError ? 'projectAuthenticationRequired' : 'projectRegistrationFailed' })
          return
        } finally {
          isRegistering.current = false
        }
        dispatch({ type: 'projectRegistered', project })
      },
    },
  }
}
