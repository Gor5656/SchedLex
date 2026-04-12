import { useState, type FormEvent } from 'react';
import { TimeSelect } from '../components/TimeSelect';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { AvailabilityBlock } from '../types';
import { combineDateAndTime, formatDateTimeRange24, isQuarterHourTime, isTimeWithinRange } from '../utils/dateTime';

interface AvailabilityPageProps {
  blocks: AvailabilityBlock[];
  onCreate: (payload: { startTime: string; endTime: string; reason: string }) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function AvailabilityPage({ blocks, onCreate, onDelete }: AvailabilityPageProps) {
  const [form, setForm] = useState({
    startDate: '',
    startTime: '',
    endDate: '',
    endTime: '',
    reason: ''
  });
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    const startDateTime = combineDateAndTime(form.startDate, form.startTime);
    const endDateTime = combineDateAndTime(form.endDate, form.endTime);

    if (!isQuarterHourTime(form.startTime) || !isQuarterHourTime(form.endTime)) {
      setError('Choose start and end times in 15-minute steps.');
      return;
    }

    if (!isTimeWithinRange(form.startTime, '09:00', '17:00')) {
      setError('Start time must be between 09:00 and 17:00.');
      return;
    }

    if (!isTimeWithinRange(form.endTime, '10:00', '18:00')) {
      setError('End time must be between 10:00 and 18:00.');
      return;
    }

    if (!startDateTime || !endDateTime || new Date(endDateTime) <= new Date(startDateTime)) {
      setError('End time must be after start time.');
      return;
    }

    try {
      await onCreate({
        startTime: startDateTime,
        endTime: endDateTime,
        reason: form.reason
      });
      setForm({
        startDate: '',
        startTime: '',
        endDate: '',
        endTime: '',
        reason: ''
      });
      setMessage('Busy block created successfully.');
    } catch (err) {
      setError(getErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="My Availability" subtitle="Manage only your own busy time blocks. Scheduling still reads all users' availability." />

      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={handleSubmit}>
          <h3>Add Busy Block</h3>
          <label>
            Start Date
            <input
              type="date"
              value={form.startDate}
              onChange={(event) => setForm((current) => ({ ...current, startDate: event.target.value }))}
              required
            />
          </label>
          <label>
            Start Time
            <TimeSelect value={form.startTime} onChange={(value) => setForm((current) => ({ ...current, startTime: value }))} minTime="09:00" maxTime="17:00" required />
          </label>
          <label>
            End Date
            <input
              type="date"
              value={form.endDate}
              onChange={(event) => setForm((current) => ({ ...current, endDate: event.target.value }))}
              required
            />
          </label>
          <label>
            End Time
            <TimeSelect value={form.endTime} onChange={(value) => setForm((current) => ({ ...current, endTime: value }))} minTime="10:00" maxTime="18:00" required />
          </label>
          <label>
            Reason
            <input
              value={form.reason}
              onChange={(event) => setForm((current) => ({ ...current, reason: event.target.value }))}
            />
          </label>
          <button className="primary-button" type="submit">
            Save Busy Block
          </button>
        </form>

        <div className="panel">
          <h3>My Busy Time</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th>Window</th>
                <th>Reason</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {blocks.map((block) => (
                <tr key={block.id}>
                  <td>{formatDateTimeRange24(block.startTime, block.endTime)}</td>
                  <td>{block.reason}</td>
                  <td className="row-actions">
                    <button className="ghost-button danger" type="button" onClick={() => onDelete(block.id)}>
                      Delete
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}

function getErrorMessage(error: unknown) {
  return error instanceof Error ? error.message : 'Something went wrong.';
}
