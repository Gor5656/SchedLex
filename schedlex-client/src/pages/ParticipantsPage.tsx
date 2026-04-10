import { useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { Participant, ParticipantRole } from '../types';

interface ParticipantsPageProps {
  participants: Participant[];
  onCreate: (payload: Omit<Participant, 'id'>) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

const defaultForm: Omit<Participant, 'id'> = {
  fullName: '',
  role: 'Judge'
};

export function ParticipantsPage({ participants, onCreate, onDelete }: ParticipantsPageProps) {
  const [form, setForm] = useState(defaultForm);
  const [message, setMessage] = useState<string>('');
  const [error, setError] = useState<string>('');

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      await onCreate(form);
      setForm(defaultForm);
      setMessage('Participant created successfully.');
    } catch (err) {
      setError(getErrorMessage(err));
    }
  };

  const handleDelete = async (id: number) => {
    setMessage('');
    setError('');

    try {
      await onDelete(id);
      setMessage('Participant deleted successfully.');
    } catch (err) {
      setError(getErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Participants" subtitle="Manage judges, prosecutors, and defenders assigned to court cases." />

      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={handleSubmit}>
          <h3>Add Participant</h3>
          <label>
            Full Name
            <input
              value={form.fullName}
              onChange={(event) => setForm((current) => ({ ...current, fullName: event.target.value }))}
              required
            />
          </label>
          <label>
            Role
            <select
              value={form.role}
              onChange={(event) =>
                setForm((current) => ({ ...current, role: event.target.value as ParticipantRole }))
              }
            >
              <option value="Judge">Judge</option>
              <option value="Prosecutor">Prosecutor</option>
              <option value="Defender">Defender</option>
            </select>
          </label>
          <button className="primary-button" type="submit">
            Save Participant
          </button>
        </form>

        <div className="panel">
          <h3>Participant Directory</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th>Name</th>
                <th>Role</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {participants.map((participant) => (
                <tr key={participant.id}>
                  <td>{participant.fullName}</td>
                  <td>{participant.role}</td>
                  <td className="row-actions">
                    <button className="ghost-button danger" type="button" onClick={() => handleDelete(participant.id)}>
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
