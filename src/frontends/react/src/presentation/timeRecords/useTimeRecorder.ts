import { useEffect, useState, useSyncExternalStore } from 'react'
import type { TimeRecordGateway } from './timeRecordGateway'
import { TimeRecorderViewModel } from './timeRecorderViewModel'

export function useTimeRecorder(timeRecords: TimeRecordGateway) {
  const [viewModel] = useState(() => new TimeRecorderViewModel(timeRecords))
  const snapshot = useSyncExternalStore(viewModel.subscribe, viewModel.getSnapshot)

  useEffect(() => {
    void viewModel.loadTimeRecords()
  }, [viewModel])

  return { ...snapshot, toggleRecording: viewModel.toggleRecording }
}
