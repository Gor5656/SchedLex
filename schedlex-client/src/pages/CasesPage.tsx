import { useMemo, useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { CasePriority, CourtCase, Participant } from '../types';

interface CasesPageProps {
  cases: CourtCase[];
  participants: Participant[];
  onCreate: (payload: Omit<CourtCase, 'id' | 'judgeName' | 'prosecutorName' | 'defenderNames' | 'defenderNamesDisplay'>) => Promise<void>;
  onUpdate: (id: number, payload: Omit<CourtCase, 'id' | 'judgeName' | 'prosecutorName' | 'defenderNames' | 'defenderNamesDisplay'>) => Promise<void>;
  onDelete: (id: number) => Promise<void>;
}

export function CasesPage({ cases, participants, onCreate, onUpdate, onDelete }: CasesPageProps) {
  const judges = useMemo(() => participants.filter((item) => item.role === 'Judge'), [participants]);
  const prosecutors = useMemo(() => participants.filter((item) => item.role === 'Prosecutor'), [participants]);
  const defenders = useMemo(() => participants.filter((item) => item.role === 'Defender'), [participants]);

  const [form, setForm] = useState({
    caseNumber: '',
    title: '',
    durationMinutes: 60,
    priority: 'Medium' as CasePriority,
    judgeId: 0,
    prosecutorId: 0,
    defenderIds: [] as number[]
  });
  const [editingId, setEditingId] = useState<number | null>(null);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      const payload = {
        ...form,
        judgeId: form.judgeId || judges[0]?.id || 0,
        prosecutorId: form.prosecutorId || prosecutors[0]?.id || 0,
        defenderIds: form.defenderIds.length > 0 ? form.defenderIds : [defenders[0]?.id || 0]
      };

      if (editingId) {
        await onUpdate(editingId, payload);
        setMessage('Case updated successfully. Existing hearings are marked Conflict if new participants are unavailable.');
      } else {
        await onCreate(payload);
        setMessage('Case created successfully.');
      }

      setForm({
        caseNumber: '',
        title: '',
        durationMinutes: 60,
        priority: 'Medium',
        judgeId: 0,
        prosecutorId: 0,
        defenderIds: []
      });
      setEditingId(null);
    } catch (err) {
      setError(getErrorMessage(err));
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Court Cases" subtitle="Create cases with the assigned legal participants and hearing duration." />

      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={handleSubmit}>
          <h3>{editingId ? 'Edit Case' : 'Add Case'}</h3>
          <label>
            Case Number
            <input
              value={form.caseNumber}
              onChange={(event) => setForm((current) => ({ ...current, caseNumber: event.target.value }))}
              required
            />
          </label>
          <label>
            Title
            <input
              value={form.title}
              onChange={(event) => setForm((current) => ({ ...current, title: event.target.value }))}
              required
            />
          </label>
          <label>
            Duration (minutes)
            <input
              type="number"
              min={30}
              step={30}
              value={form.durationMinutes}
              onChange={(event) =>
                setForm((current) => ({ ...current, durationMinutes: Number(event.target.value) }))
              }
              required
            />
          </label>
          <label>
            Priority
            <select
              value={form.priority}
              onChange={(event) => setForm((current) => ({ ...current, priority: event.target.value as CasePriority }))}
            >
              <option value="Low">Low</option>
              <option value="Medium">Medium</option>
              <option value="High">High</option>
            </select>
          </label>
          <label>
            Judge
            <select
              value={form.judgeId || judges[0]?.id || ''}
              onChange={(event) => setForm((current) => ({ ...current, judgeId: Number(event.target.value) }))}
            >
              {judges.map((judge) => (
                <option key={judge.id} value={judge.id}>
                  {judge.fullName}
                </option>
              ))}
            </select>
          </label>
          <label>
            Prosecutor
            <select
              value={form.prosecutorId || prosecutors[0]?.id || ''}
              onChange={(event) =>
                setForm((current) => ({ ...current, prosecutorId: Number(event.target.value) }))
              }
            >
              {prosecutors.map((participant) => (
                <option key={participant.id} value={participant.id}>
                  {participant.fullName}
                </option>
              ))}
            </select>
          </label>
          <label>
            Defenders
            <select
              multiple
              value={(form.defenderIds.length > 0 ? form.defenderIds : [defenders[0]?.id || 0]).map(String)}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  defenderIds: Array.from(event.target.selectedOptions).map((option) => Number(option.value))
                }))
              }
            >
              {defenders.map((participant) => (
                <option key={participant.id} value={participant.id}>
                  {participant.fullName}
                </option>
              ))}
            </select>
          </label>
          <button className="primary-button" type="submit">
            {editingId ? 'Update Case' : 'Save Case'}
          </button>
          {editingId ? (
            <button
              className="ghost-button"
              type="button"
              onClick={() => {
                setEditingId(null);
                setForm({ caseNumber: '', title: '', durationMinutes: 60, priority: 'Medium', judgeId: 0, prosecutorId: 0, defenderIds: [] });
              }}
            >
              Cancel Edit
            </button>
          ) : null}
        </form>

        <div className="panel">
          <h3>Case Register</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th>Case</th>
                <th>Priority</th>
                <th>Assigned Team</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {cases.map((courtCase) => (
                <tr key={courtCase.id}>
                  <td>
                    <strong>{courtCase.caseNumber}</strong>
                    <div>{courtCase.title}</div>
                    <div>{courtCase.durationMinutes} min</div>
                  </td>
                  <td>{courtCase.priority}</td>
                  <td>
                    <div>{courtCase.judgeName}</div>
                    <div>{courtCase.prosecutorName}</div>
                    <div>{courtCase.defenderNamesDisplay || courtCase.defenderNames.join(', ')}</div>
                  </td>
                  <td className="row-actions">
                    <button
                      className="ghost-button"
                      type="button"
                      onClick={() => {
                        setEditingId(courtCase.id);
                        setForm({
                          caseNumber: courtCase.caseNumber,
                          title: courtCase.title,
                          durationMinutes: courtCase.durationMinutes,
                          priority: courtCase.priority,
                          judgeId: courtCase.judgeId,
                          prosecutorId: courtCase.prosecutorId,
                          defenderIds: courtCase.defenderIds
                        });
                      }}
                    >
                      Edit
                    </button>
                    <button className="ghost-button danger" type="button" onClick={() => onDelete(courtCase.id)}>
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
