import { useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { AvailabilityBlock } from '../types';

interface DefenderAvailabilityPageProps {
  blocks: AvailabilityBlock[];
  onCreate: (payload: { startTime: string; endTime: string; reason: string }) => Promise<void>;
  onUpdate: (id: number, payload: { startTime: string; endTime: string; reason: string }) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function DefenderAvailabilityPage({ blocks, onCreate, onUpdate, onDelete }: DefenderAvailabilityPageProps) {
  const [form, setForm] = useState({ startTime: '', endTime: '', reason: '' });
  const [editingId, setEditingId] = useState<number | null>(null);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      const payload = {
        ...form,
        startTime: new Date(form.startTime).toISOString(),
        endTime: new Date(form.endTime).toISOString()
      };

      if (editingId) {
        await onUpdate(editingId, payload);
        setMessage('Availability block updated.');
      } else {
        await onCreate(payload);
        setMessage('Availability block added.');
      }

      setForm({ startTime: '', endTime: '', reason: '' });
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
            Start Time
            <input type="datetime-local" value={form.startTime} onChange={(event) => setForm({ ...form, startTime: event.target.value })} required />
          </label>
          <label>
            End Time
            <input type="datetime-local" value={form.endTime} onChange={(event) => setForm({ ...form, endTime: event.target.value })} required />
          </label>
          <label>
            Reason
            <input value={form.reason} onChange={(event) => setForm({ ...form, reason: event.target.value })} />
          </label>
          <button className="primary-button" type="submit">{editingId ? 'Update' : 'Add'} Busy Time</button>
          {editingId ? (
            <button className="ghost-button" type="button" onClick={() => {
              setEditingId(null);
              setForm({ startTime: '', endTime: '', reason: '' });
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
                  <td className="nowrap-cell">{formatRange(block.startTime, block.endTime)}</td>
                  <td>{block.reason}</td>
                  <td className="row-actions">
                    <button className="ghost-button" type="button" onClick={() => {
                      setEditingId(block.id);
                      setForm({
                        startTime: toInputDate(block.startTime),
                        endTime: toInputDate(block.endTime),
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

function formatRange(start: string, end: string) {
  return `${new Date(start).toLocaleString()} to ${new Date(end).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}`;
}

function toInputDate(value: string) {
  const date = new Date(value);
  const offset = date.getTimezoneOffset() * 60000;
  return new Date(date.getTime() - offset).toISOString().slice(0, 16);
}
