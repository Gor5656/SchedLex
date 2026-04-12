import { useState, type FormEvent } from 'react';
import { TimeSelect } from '../components/TimeSelect';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { AvailabilityBlock } from '../types';
import { combineDateAndTime, formatDateTimeRange24, isQuarterHourTime, isTimeWithinRange, splitDateTimeInput, toApiLocalDateTime } from '../utils/dateTime';

interface DefenderAvailabilityPageProps {
  blocks: AvailabilityBlock[];
  onCreate: (payload: { startTime: string; endTime: string; reason: string }) => Promise<void>;
  onUpdate: (id: number, payload: { startTime: string; endTime: string; reason: string }) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function DefenderAvailabilityPage({ blocks, onCreate, onUpdate, onDelete }: DefenderAvailabilityPageProps) {
  const [form, setForm] = useState({ startDate: '', startTime: '', endDate: '', endTime: '', reason: '' });
  const [editingId, setEditingId] = useState<number | null>(null);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const submit = async (event: FormEvent) => {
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
      const payload = {
        startTime: toApiLocalDateTime(startDateTime),
        endTime: toApiLocalDateTime(endDateTime),
        reason: form.reason
      };

      if (editingId) {
        await onUpdate(editingId, payload);
        setMessage('Availability block updated.');
      } else {
        await onCreate(payload);
        setMessage('Availability block added.');
      }

      setForm({ startDate: '', startTime: '', endDate: '', endTime: '', reason: '' });
      setEditingId(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not save availability.');
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="My Availability" subtitle="Manage your own defender busy time. Other users cannot be edited here." />
      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={submit}>
          <h3>{editingId ? 'Edit Busy Time' : 'Add Busy Time'}</h3>
          <label>
            Start Date
            <input type="date" value={form.startDate} onChange={(event) => setForm({ ...form, startDate: event.target.value })} required />
          </label>
          <label>
            Start Time
            <TimeSelect value={form.startTime} onChange={(value) => setForm({ ...form, startTime: value })} minTime="09:00" maxTime="17:00" required />
          </label>
          <label>
            End Date
            <input type="date" value={form.endDate} onChange={(event) => setForm({ ...form, endDate: event.target.value })} required />
          </label>
          <label>
            End Time
            <TimeSelect value={form.endTime} onChange={(value) => setForm({ ...form, endTime: value })} minTime="10:00" maxTime="18:00" required />
          </label>
          <label>
            Reason
            <input value={form.reason} onChange={(event) => setForm({ ...form, reason: event.target.value })} />
          </label>
          <button className="primary-button" type="submit">{editingId ? 'Update' : 'Add'} Busy Time</button>
          {editingId ? (
            <button className="ghost-button" type="button" onClick={() => {
              setEditingId(null);
              setForm({ startDate: '', startTime: '', endDate: '', endTime: '', reason: '' });
            }}>
              Cancel Edit
            </button>
          ) : null}
        </form>

        <div className="panel">
          <h3>My Busy Time</h3>
          <table className="data-table">
            <thead><tr><th>Window</th><th>Reason</th><th /></tr></thead>
            <tbody>
              {blocks.map((block) => (
                <tr key={block.id}>
                  <td className="nowrap-cell">{formatDateTimeRange24(block.startTime, block.endTime)}</td>
                  <td>{block.reason}</td>
                  <td className="row-actions">
                    <button className="ghost-button" type="button" onClick={() => {
                      const start = splitDateTimeInput(block.startTime);
                      const end = splitDateTimeInput(block.endTime);
                      setEditingId(block.id);
                      setForm({
                        startDate: start.date,
                        startTime: start.time,
                        endDate: end.date,
                        endTime: end.time,
                        reason: block.reason
                      });
                    }}>Edit</button>
                    <button className="ghost-button danger" type="button" onClick={() => onDelete(block.id)}>Delete</button>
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
