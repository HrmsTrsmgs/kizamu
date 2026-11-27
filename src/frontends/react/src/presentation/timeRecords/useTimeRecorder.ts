import { useLayoutEffect, useState, useSyncExternalStore } from 'react'
import type { TimeRecordGateway } from './timeRecordGateway'
import { TimeRecorderSession } from './timeRecorderSession'

export function useTimeRecorder(timeRecords: TimeRecordGateway | undefined) {
  const [session] = useState(() => new TimeRecorderSession())
  const snapshot = useSyncExternalStore(session.subscribe, session.getSnapshot)

  useLayoutEffect(() => {
    if (timeRecords) {
      session.connect(timeRecords)
      void session.loadTimeRecords()
    } else {
      session.close()
    }
  }, [session, timeRecords])

  useLayoutEffect(() => () => session.close(), [session])

  return {
    ...snapshot,
    selectProject: session.selectProject,
    toggleRecording: session.toggleRecording,
    startTimeRecord: session.startTimeRecord,
    endTimeRecord: session.endTimeRecord,
    reloadTimeRecords: session.reloadTimeRecords,
  }
}
