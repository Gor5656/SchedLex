import { useState, type FormEvent } from 'react';
import { TimeSelect } from '../components/TimeSelect';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { Courtroom, CourtroomAvailability } from '../types';
import { combineDateAndTime, formatDateTimeRange24 } from '../utils/dateTime';

interface CourtroomAvailabilityPageProps {
  blocks: CourtroomAvailability[];
  courtrooms: Courtroom[];
  onCreate: (payload: Omit<CourtroomAvailability, 'id' | 'courtroomName'>) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function CourtroomAvailabilityPage({ blocks, courtrooms, onCreate, onDelete }: CourtroomAvailabilityPageProps) {
  const [form, setForm] = useState({ courtroomId: courtrooms[0]?.id ?? 0, startDate: '', startTime: '', endDate: '', endTime: '', reason: '' });
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');
    try {
      await onCreate({
        courtroomId: form.courtroomId,
        startTime: combineDateAndTime(form.startDate, form.startTime),
        endTime: combineDateAndTime(form.endDate, form.endTime),
        reason: form.reason
      });
      setForm({ courtroomId: courtrooms[0]?.id ?? 0, startDate: '', startTime: '', endDate: '', endTime: '', reason: '' });
      setMessage('Courtroom busy block saved.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not save courtroom availability.');
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Courtroom Availability" subtitle="Mark courtroom busy windows so scheduling can prevent double booking." />
      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={submit}>
          <h3>Add Courtroom Busy Block</h3>
          <label>
            Courtroom
            <select value={form.courtroomId} onChange={(event) => setForm({ ...form, courtroomId: Number(event.target.value) })}>
              {courtrooms.map((room) => <option key={room.id} value={room.id}>{room.name}</option>)}
            </select>
          </label>
          <label>Start Date<input type="date" value={form.startDate} onChange={(event) => setForm({ ...form, startDate: event.target.value })} required /></label>
          <label>Start Time<TimeSelect value={form.startTime} onChange={(value) => setForm({ ...form, startTime: value })} required /></label>
          <label>End Date<input type="date" value={form.endDate} onChange={(event) => setForm({ ...form, endDate: event.target.value })} required /></label>
          <label>End Time<TimeSelect value={form.endTime} onChange={(value) => setForm({ ...form, endTime: value })} required /></label>
          <label>Reason<input value={form.reason} onChange={(event) => setForm({ ...form, reason: event.target.value })} /></label>
          <button className="primary-button" type="submit">Save Block</button>
        </form>

        <div className="panel">
          <h3>Room Busy Blocks</h3>
          <table className="data-table">
            <thead><tr><th>Courtroom</th><th>Window</th><th>Reason</th><th /></tr></thead>
            <tbody>
              {blocks.map((block) => (
                <tr key={block.id}>
                  <td>{block.courtroomName}</td>
                  <td className="nowrap-cell">{formatDateTimeRange24(block.startTime, block.endTime)}</td>
                  <td>{block.reason}</td>
                  <td className="row-actions"><button className="ghost-button danger" type="button" onClick={() => onDelete(block.id)}>Delete</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
