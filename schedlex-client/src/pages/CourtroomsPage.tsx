import { useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { Courtroom } from '../types';

interface CourtroomsPageProps {
  courtrooms: Courtroom[];
  onCreate: (payload: Omit<Courtroom, 'id'>) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function CourtroomsPage({ courtrooms, onCreate, onDelete }: CourtroomsPageProps) {
  const [form, setForm] = useState<Omit<Courtroom, 'id'>>({ name: '', capacity: 20 });
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      await onCreate(form);
      setForm({ name: '', capacity: 20 });
      setMessage('Courtroom created successfully.');
    } catch (err) {
      setError(getErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Courtrooms" subtitle="Manage rooms that can host scheduled hearings." />

      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={handleSubmit}>
          <h3>Add Courtroom</h3>
          <label>
            Name
            <input value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} required />
          </label>
          <label>
            Capacity
            <input
              type="number"
              min={1}
              value={form.capacity}
              onChange={(event) => setForm({ ...form, capacity: Number(event.target.value) })}
              required
            />
          </label>
          <button className="primary-button" type="submit">
            Save Courtroom
          </button>
        </form>

        <div className="panel">
          <h3>Room Inventory</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th>Name</th>
                <th>Capacity</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {courtrooms.map((room) => (
                <tr key={room.id}>
                  <td>{room.name}</td>
                  <td>{room.capacity}</td>
                  <td className="row-actions">
                    <button className="ghost-button danger" type="button" onClick={() => onDelete(room.id)}>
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
