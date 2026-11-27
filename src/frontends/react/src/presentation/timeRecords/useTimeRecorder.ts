import { useLayoutEffect, useState, useSyncExternalStore } from 'react'
import type { TimeRecordGateway } from './timeRecordGateway'
import { TimeRecorderViewModel } from './timeRecorderViewModel'

export function useTimeRecorder(timeRecords: TimeRecordGateway | undefined) {
  const [viewModel] = useState(() => new TimeRecorderViewModel())
  const snapshot = useSyncExternalStore(viewModel.subscribe, viewModel.getSnapshot)

  useLayoutEffect(() => {
    if (timeRecords) {
      viewModel.connect(timeRecords)
      void viewModel.loadTimeRecords()
    } else {
      viewModel.close()
    }
  }, [viewModel, timeRecords])

  useLayoutEffect(() => () => viewModel.close(), [viewModel])

  return {
    ...snapshot,
    selectProject: viewModel.selectProject,
    toggleRecording: viewModel.toggleRecording,
    startTimeRecord: viewModel.startTimeRecord,
    endTimeRecord: viewModel.endTimeRecord,
    reloadTimeRecords: viewModel.reloadTimeRecords,
  }
}
