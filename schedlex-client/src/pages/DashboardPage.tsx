import type { DashboardData } from '../types';
import { SectionHeader } from '../components/SectionHeader';
import { StatCard } from '../components/StatCard';
import { StatusBadge } from '../components/StatusBadge';

interface DashboardPageProps {
  data: DashboardData;
}

export function DashboardPage({ data }: DashboardPageProps) {
  const scheduledHearings = data.hearings.filter((item) =>
    !['Cancelled', 'Rejected', 'Completed'].includes(item.status)
  );
  const nextHearings = [...scheduledHearings]
    .sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime())
    .slice(0, 5);

  return (
    <div className="page-stack">
      <SectionHeader
        title="Court Hearing Dashboard"
        subtitle="Track legal participants, active cases, and the next available hearings from one demo workspace."
      />

      <section className="stats-grid">
        <StatCard label="Participants" value={data.participants.length} helper="Judges, prosecutors, defenders" />
        <StatCard label="Court Cases" value={data.courtCases.length} helper="Seeded and editable case records" />
        <StatCard label="Courtrooms" value={data.courtrooms.length} helper="Available rooms for scheduling" />
        <StatCard label="Busy Blocks" value={data.availabilityBlocks.length} helper="Existing conflicts in the calendar" />
      </section>

      <section className="dashboard-grid">
        <div className="panel">
          <h3>Upcoming Hearings</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th>Case</th>
                <th>When</th>
                <th>Courtroom</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {nextHearings.map((hearing) => (
                <tr key={hearing.id}>
                  <td>
                    <strong>{hearing.caseNumber}</strong>
                    <div>{hearing.caseTitle}</div>
                  </td>
                  <td className="nowrap-cell">{formatDateTimeRange(hearing.startTime, hearing.endTime)}</td>
                  <td>{hearing.courtroomName}</td>
                  <td className="nowrap-cell">
                    <StatusBadge status={hearing.status} />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="panel">
          <h3>Case Priority Snapshot</h3>
          <div className="priority-list">
            {data.courtCases.map((courtCase) => (
              <div key={courtCase.id} className="priority-item">
                <div>
                  <strong>{courtCase.caseNumber}</strong>
                  <p>{courtCase.title}</p>
                </div>
                <span className={`priority-pill ${courtCase.priority.toLowerCase()}`}>{courtCase.priority}</span>
              </div>
            ))}
          </div>
        </div>
      </section>
    </div>
  );
}

function formatDateTimeRange(start: string, end: string) {
  const startDate = new Date(start);
  const endDate = new Date(end);

  return `${startDate.toLocaleDateString()} ${startDate.toLocaleTimeString([], {
    hour: '2-digit',
    minute: '2-digit'
  })} to ${endDate.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}`;
}
