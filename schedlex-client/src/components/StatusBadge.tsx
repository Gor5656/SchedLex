import type { HearingStatus } from '../types';

interface StatusBadgeProps {
  status: HearingStatus;
}

export function StatusBadge({ status }: StatusBadgeProps) {
  return <span className={`status-badge ${status.toLowerCase()}`}>{status}</span>;
}
