import { useEffect, useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import { StatusBadge } from '../components/StatusBadge';
import type { AppUser, Hearing, Participant, UserRole } from '../types';

interface AdminPageProps {
  hearings: Hearing[];
  participants: Participant[];
  loadUsers: () => Promise<AppUser[]>;
  createUser: (payload: UserAdminCreatePayload) => Promise<void>;
  updateUser: (id: number, payload: UserAdminUpdatePayload) => Promise<void>;
  resetPassword: (id: number, temporaryPassword: string) => Promise<void>;
  deactivateUser: (id: number) => Promise<void>;
  currentUserId: number;
  onApprove: (id: number) => Promise<void>;
  onCancel: (id: number) => Promise<void>;
}

interface UserAdminCreatePayload extends UserAdminUpdatePayload {
  password: string;
}

interface UserAdminUpdatePayload {
  fullName: string;
  email: string;
  role: string;
  participantId?: number;
  isActive: boolean;
  mustChangePassword: boolean;
}

const defaultForm: UserAdminCreatePayload = {
  fullName: '',
  email: '',
  password: 'ChangeMe123!',
  role: 'Assistant',
  participantId: undefined,
  isActive: true,
  mustChangePassword: true
};

export function AdminPage({
  hearings,
  participants,
  loadUsers,
  createUser,
  updateUser,
  resetPassword,
  deactivateUser,
  currentUserId,
  onApprove,
  onCancel
}: AdminPageProps) {
  const [users, setUsers] = useState<AppUser[]>([]);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [form, setForm] = useState<UserAdminCreatePayload>(defaultForm);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [resetPasswordValue, setResetPasswordValue] = useState('Reset123!');

  useEffect(() => {
    void refreshUsers();
  }, []);

  const linkedParticipants = participants.filter((participant) =>
    form.role === 'Defender'
      ? participant.role === 'Defender'
      : form.role === 'Judge'
        ? participant.role === 'Judge'
        : false
  );

  const refreshUsers = async () => {
    setUsers(await loadUsers());
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      const payload = {
        ...form,
        participantId: needsParticipant(form.role) ? form.participantId : undefined
      };

      if (editingId) {
        await updateUser(editingId, payload);
        setMessage('User updated.');
      } else {
        await createUser(payload);
        setMessage('User created with the temporary password.');
      }

      setForm(defaultForm);
      setEditingId(null);
      await refreshUsers();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not save user.');
    }
  };

  const startEdit = (user: AppUser) => {
    setEditingId(user.id);
    setForm({
      fullName: user.fullName,
      email: user.email,
      password: '',
      role: user.role,
      participantId: user.participantId,
      isActive: user.isActive,
      mustChangePassword: user.mustChangePassword
    });
  };

  const resetUserPassword = async (user: AppUser) => {
    setMessage('');
    setError('');

    try {
      await resetPassword(user.id, resetPasswordValue);
      await refreshUsers();
      setMessage(`Temporary password reset for ${user.fullName}.`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not reset password.');
    }
  };

  const deactivateUserAccount = async (user: AppUser) => {
    setMessage('');
    setError('');

    if (user.id === currentUserId) {
      setError('You cannot deactivate your own admin account.');
      return;
    }

    if (!window.confirm(`Deactivate ${user.fullName}? They will no longer be able to sign in.`)) {
      return;
    }

    try {
      await deactivateUser(user.id);
      await refreshUsers();
      setMessage(`${user.fullName} was deactivated.`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not deactivate user.');
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Admin Control Panel" subtitle="Create accounts, reset temporary passwords, and review scheduled hearings." />
      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={submit}>
          <h3>{editingId ? 'Edit User' : 'Create User'}</h3>
          <label>Full Name<input value={form.fullName} onChange={(event) => setForm({ ...form, fullName: event.target.value })} required /></label>
          <label>Email / Login<input type="email" value={form.email} onChange={(event) => setForm({ ...form, email: event.target.value })} required /></label>
          {!editingId ? (
            <label>Temporary Password<input value={form.password} onChange={(event) => setForm({ ...form, password: event.target.value })} required minLength={6} /></label>
          ) : null}
          <label>
            Role
            <select value={form.role} onChange={(event) => setForm({ ...form, role: event.target.value as UserRole, participantId: undefined })}>
              <option value="Admin">Admin</option>
              <option value="Judge">Judge</option>
              <option value="Assistant">Assistant</option>
              <option value="Defender">Defender</option>
            </select>
          </label>
          {needsParticipant(form.role) ? (
            <label>
              Linked {form.role} Participant
              <select
                value={form.participantId ?? ''}
                onChange={(event) => setForm({ ...form, participantId: Number(event.target.value) || undefined })}
                required={form.role === 'Defender'}
              >
                <option value="">Select participant</option>
                {linkedParticipants.map((participant) => (
                  <option key={participant.id} value={participant.id}>{participant.fullName}</option>
                ))}
              </select>
            </label>
          ) : null}
          <label className="inline-check">
            <input type="checkbox" checked={form.isActive} onChange={(event) => setForm({ ...form, isActive: event.target.checked })} />
            Active account
          </label>
          <label className="inline-check">
            <input type="checkbox" checked={form.mustChangePassword} onChange={(event) => setForm({ ...form, mustChangePassword: event.target.checked })} />
            Must change password on next login
          </label>
          <button className="primary-button" type="submit">{editingId ? 'Update User' : 'Create User'}</button>
          {editingId ? (
            <button className="ghost-button" type="button" onClick={() => { setEditingId(null); setForm(defaultForm); }}>
              Cancel Edit
            </button>
          ) : null}
        </form>

        <div className="panel">
          <h3>User Accounts</h3>
          <label>
            Reset Password Value
            <input value={resetPasswordValue} onChange={(event) => setResetPasswordValue(event.target.value)} minLength={6} />
          </label>
          <table className="data-table">
            <thead><tr><th>User</th><th>Role</th><th>Status</th><th /></tr></thead>
            <tbody>
              {users.map((user) => (
                <tr key={user.id}>
                  <td><strong>{user.fullName}</strong><div>{user.email}</div></td>
                  <td>{user.role}</td>
                  <td>{user.isActive ? 'Active' : 'Inactive'}{user.mustChangePassword ? ' / Must change password' : ''}</td>
                  <td className="row-actions">
                    <button className="ghost-button" type="button" onClick={() => startEdit(user)}>Edit</button>
                    <button className="ghost-button" type="button" onClick={() => resetUserPassword(user)}>Reset Password</button>
                    <button
                      className="ghost-button danger"
                      type="button"
                      disabled={!user.isActive || user.id === currentUserId}
                      onClick={() => deactivateUserAccount(user)}
                    >
                      Deactivate
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="panel">
        <h3>Hearing Review</h3>
        <table className="data-table">
          <thead><tr><th>Case</th><th>When</th><th>Requested By</th><th>Status</th><th /></tr></thead>
          <tbody>
            {hearings.map((hearing) => (
              <tr key={hearing.id}>
                <td><strong>{hearing.caseNumber}</strong><div>{hearing.caseTitle}</div></td>
                <td className="nowrap-cell">{new Date(hearing.startTime).toLocaleString()}</td>
                <td>{hearing.scheduledByUserName || 'System seed'}</td>
                <td><StatusBadge status={hearing.status} /></td>
                <td className="row-actions">
                  <button className="ghost-button" type="button" onClick={() => onApprove(hearing.id)}>Approve</button>
                  <button className="ghost-button danger" type="button" onClick={() => onCancel(hearing.id)}>Cancel</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  );
}

function needsParticipant(role: string) {
  return role === 'Defender' || role === 'Judge';
}
