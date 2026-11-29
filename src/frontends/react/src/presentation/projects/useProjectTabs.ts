import { useReducer, useState } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { ProjectGateway } from './projectGateway'
import { initialProjectTabsViewState, projectTabsReducer } from './projectTabsReducer'

export function useProjectTabs(gateway: ProjectGateway) {
  const [state, dispatch] = useReducer(projectTabsReducer, initialProjectTabsViewState)
  const [selectedProject, selectProject] = useState<Project>()

  return {
    projects: state.projects,
    selectedProject,
    selectProject,
    registration: {
      ...state.registration,
      open: () => dispatch({ type: 'dialogOpened' }),
      changeName: (name: string) => dispatch({ type: 'projectNameChanged', name }),
      cancel: () => dispatch({ type: 'dialogCancelled' }),
      register: async () => {
        let project: Project
        try {
          project = await gateway.registerProject(state.registration.projectName)
        } catch (error) {
          dispatch({ type: error instanceof AuthenticationRequiredError ? 'projectAuthenticationRequired' : 'projectRegistrationFailed' })
          return
        }
        dispatch({ type: 'projectRegistered', project })
      },
    },
  }
}
