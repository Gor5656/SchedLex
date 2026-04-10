import { SectionHeader } from '../components/SectionHeader';
import { StatusBadge } from '../components/StatusBadge';
import type { Hearing } from '../types';

interface DefenderHearingsPageProps {
  hearings: Hearing[];
}

export function DefenderHearingsPage({ hearings }: DefenderHearingsPageProps) {
  return (
    <div className="page-stack">
      <SectionHeader title="My Hearings" subtitle="Hearings where you are assigned as a defender." />

      <section className="panel">
        <h3>Assigned Hearings</h3>
        <table className="data-table">
          <thead>
            <tr>
              <th>Case</th>
              <th>Date & Time</th>
              <th>Courtroom</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            {hearings.map((hearing) => (
              <tr key={hearing.id}>
                <td>
                  <strong>{hearing.caseNumber}</strong>
                  <div>{hearing.caseTitle}</div>
                </td>
                <td className="nowrap-cell">{formatRange(hearing.startTime, hearing.endTime)}</td>
                <td>{hearing.courtroomName}</td>
                <td><StatusBadge status={hearing.status} /></td>
              </tr>
            ))}
            {hearings.length === 0 ? (
              <tr>
                <td colSpan={4}>No assigned hearings found.</td>
              </tr>
            ) : null}
          </tbody>
        </table>
      </section>
    </div>
  );
}

function formatRange(start: string, end: string) {
  return `${new Date(start).toLocaleDateString()} ${new Date(start).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })} to ${new Date(end).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}`;
}
