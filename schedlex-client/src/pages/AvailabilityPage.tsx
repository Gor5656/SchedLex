import { useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { AvailabilityBlock, Participant } from '../types';

interface AvailabilityPageProps {
  blocks: AvailabilityBlock[];
  participants: Participant[];
  onCreate: (payload: Omit<AvailabilityBlock, 'id' | 'participantName' | 'participantRole'>) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function AvailabilityPage({ blocks, participants, onCreate, onDelete }: AvailabilityPageProps) {
  const [form, setForm] = useState({
    participantId: participants[0]?.id ?? 0,
    startTime: '',
    endTime: '',
    reason: ''
  });
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      await onCreate(form);
      setForm({
        participantId: participants[0]?.id ?? 0,
        startTime: '',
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
      <SectionHeader title="Availability Blocks" subtitle="Track time windows when a participant is unavailable for hearings." />

      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={handleSubmit}>
          <h3>Add Busy Block</h3>
          <label>
            Participant
            <select
              value={form.participantId}
              onChange={(event) => setForm((current) => ({ ...current, participantId: Number(event.target.value) }))}
            >
              {participants.map((participant) => (
                <option key={participant.id} value={participant.id}>
                  {participant.fullName} ({participant.role})
                </option>
              ))}
            </select>
          </label>
          <label>
            Start Time
            <input
              type="datetime-local"
              value={form.startTime}
              onChange={(event) => setForm((current) => ({ ...current, startTime: event.target.value }))}
              required
            />
          </label>
          <label>
            End Time
            <input
              type="datetime-local"
              value={form.endTime}
              onChange={(event) => setForm((current) => ({ ...current, endTime: event.target.value }))}
              required
            />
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
          <h3>Busy Time Calendar</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th>Participant</th>
                <th>Window</th>
                <th>Reason</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {blocks.map((block) => (
                <tr key={block.id}>
                  <td>
                    <strong>{block.participantName}</strong>
                    <div>{block.participantRole}</div>
                  </td>
                  <td>{formatDateTimeRange(block.startTime, block.endTime)}</td>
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

function formatDateTimeRange(start: string, end: string) {
  return `${new Date(start).toLocaleString()} - ${new Date(end).toLocaleTimeString([], {
    hour: '2-digit',
    minute: '2-digit'
  })}`;
}

function getErrorMessage(error: unknown) {
  return error instanceof Error ? error.message : 'Something went wrong.';
}
