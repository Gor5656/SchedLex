import { useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { Courtroom, CourtroomAvailability } from '../types';

interface CourtroomAvailabilityPageProps {
  blocks: CourtroomAvailability[];
  courtrooms: Courtroom[];
  onCreate: (payload: Omit<CourtroomAvailability, 'id' | 'courtroomName'>) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function CourtroomAvailabilityPage({ blocks, courtrooms, onCreate, onDelete }: CourtroomAvailabilityPageProps) {
  const [form, setForm] = useState({ courtroomId: courtrooms[0]?.id ?? 0, startTime: '', endTime: '', reason: '' });
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');
    try {
      await onCreate(form);
      setForm({ courtroomId: courtrooms[0]?.id ?? 0, startTime: '', endTime: '', reason: '' });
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
          <label>Start Time<input type="datetime-local" value={form.startTime} onChange={(event) => setForm({ ...form, startTime: event.target.value })} required /></label>
          <label>End Time<input type="datetime-local" value={form.endTime} onChange={(event) => setForm({ ...form, endTime: event.target.value })} required /></label>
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
                  <td className="nowrap-cell">{new Date(block.startTime).toLocaleString()} to {new Date(block.endTime).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</td>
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
