import { useEffect, useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import { StatusBadge } from '../components/StatusBadge';
import type { AppUser, Hearing, UserRole } from '../types';
import { formatDate24, formatDateTime24 } from '../utils/dateTime';

interface AdminPageProps {
  hearings: Hearing[];
  loadUsers: () => Promise<AppUser[]>;
  createUser: (payload: UserAdminCreatePayload) => Promise<void>;
  updateUser: (id: number, payload: UserAdminUpdatePayload) => Promise<void>;
  resetPassword: (id: number, temporaryPassword: string) => Promise<void>;
  deactivateUser: (id: number) => Promise<void>;
  currentUserId: number;
  onCancel: (id: number) => Promise<void>;
}

interface UserAdminCreatePayload extends UserAdminUpdatePayload {
  password: string;
}

interface UserAdminUpdatePayload {
  fullName: string;
  email: string;
  role: string;
  isActive: boolean;
  mustChangePassword: boolean;
}

const defaultForm: UserAdminCreatePayload = {
  fullName: '',
  email: '',
  password: 'ChangeMe123!',
  role: 'Assistant',
  isActive: true,
  mustChangePassword: true
};

export function AdminPage({
  hearings,
  loadUsers,
  createUser,
  updateUser,
  resetPassword,
  deactivateUser,
  currentUserId,
  onCancel
}: AdminPageProps) {
  const [users, setUsers] = useState<AppUser[]>([]);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [form, setForm] = useState<UserAdminCreatePayload>(defaultForm);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [resetPasswordValue, setResetPasswordValue] = useState('Reset123!');
  const [searchTerm, setSearchTerm] = useState('');
  const [roleFilter, setRoleFilter] = useState<'All' | UserRole>('All');

  useEffect(() => {
    void refreshUsers();
  }, []);

  const refreshUsers = async () => {
    setUsers(await loadUsers());
  };

  const visibleUsers = users.filter((user) => {
    const matchesRole = roleFilter === 'All' || user.role === roleFilter;
    const search = searchTerm.trim().toLowerCase();
    const matchesSearch =
      search.length === 0 ||
      user.fullName.toLowerCase().includes(search) ||
      user.email.toLowerCase().includes(search) ||
      user.role.toLowerCase().includes(search) ||
      user.id.toString().includes(search);

    return matchesRole && matchesSearch;
  });

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      if (editingId) {
        await updateUser(editingId, form);
        setMessage('User updated.');
      } else {
        await createUser(form);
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
      setMessage(`${user.fullName} was deleted from active access and is now inactive.`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not delete user.');
    }
  };

  const activateUserAccount = async (user: AppUser) => {
    setMessage('');
    setError('');

    try {
      await updateUser(user.id, {
        fullName: user.fullName,
        email: user.email,
        role: user.role,
        isActive: true,
        mustChangePassword: user.mustChangePassword
      });
      await refreshUsers();
      setMessage(`${user.fullName} was reactivated.`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not reactivate user.');
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Admin Control Panel" subtitle="View every account, create new users, and safely delete access by deactivating accounts." />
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
            <select value={form.role} onChange={(event) => setForm({ ...form, role: event.target.value as UserRole })}>
              <option value="Admin">Admin</option>
              <option value="Judge">Judge</option>
              <option value="Assistant">Assistant</option>
              <option value="Defender">Defender</option>
              <option value="Prosecutor">Prosecutor</option>
            </select>
          </label>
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
          <div className="info-card">
            <strong>Delete behavior</strong>
            <p>Deleting a user in this MVP performs a safe soft delete by setting the account to inactive.</p>
          </div>
        </form>

        <div className="panel">
          <div className="panel-heading">
            <div>
              <h3>All Accounts</h3>
              <p className="table-helper">Admin can view every account, filter by role, and deactivate users without removing audit history.</p>
            </div>
            <div className="table-toolbar">
              <input
                placeholder="Search by id, name, email, or role"
                value={searchTerm}
                onChange={(event) => setSearchTerm(event.target.value)}
              />
              <select value={roleFilter} onChange={(event) => setRoleFilter(event.target.value as 'All' | UserRole)}>
                <option value="All">All roles</option>
                <option value="Admin">Admin</option>
                <option value="Judge">Judge</option>
                <option value="Assistant">Assistant</option>
                <option value="Defender">Defender</option>
                <option value="Prosecutor">Prosecutor</option>
              </select>
            </div>
          </div>
          <label>
            Reset Password Value
            <input value={resetPasswordValue} onChange={(event) => setResetPasswordValue(event.target.value)} minLength={6} />
          </label>
          <table className="data-table">
            <thead>
              <tr>
                <th>Id</th>
                <th>User</th>
                <th>Role</th>
                <th>Status</th>
                <th>Created</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {visibleUsers.map((user) => (
                <tr key={user.id}>
                  <td className="nowrap-cell">{user.id}</td>
                  <td>
                    <strong>{user.fullName}</strong>
                    <div>{user.email}</div>
                  </td>
                  <td>{user.role}</td>
                  <td>
                    <span className={`status-chip ${user.isActive ? 'active' : 'inactive'}`}>
                      {user.isActive ? 'Active' : 'Inactive'}
                    </span>
                    {user.mustChangePassword ? <div className="status-note">Must change password</div> : null}
                  </td>
                  <td className="nowrap-cell">{formatDate24(user.createdAt)}</td>
                  <td className="row-actions">
                    <button className="ghost-button" type="button" onClick={() => startEdit(user)}>Edit</button>
                    <button className="ghost-button" type="button" onClick={() => resetUserPassword(user)}>Reset Password</button>
                    {user.isActive ? (
                      <button
                        className="ghost-button danger"
                        type="button"
                        disabled={user.id === currentUserId}
                        onClick={() => deactivateUserAccount(user)}
                      >
                        Delete
                      </button>
                    ) : (
                      <button className="ghost-button" type="button" onClick={() => activateUserAccount(user)}>
                        Activate
                      </button>
                    )}
                  </td>
                </tr>
              ))}
              {visibleUsers.length === 0 ? (
                <tr>
                  <td colSpan={6} className="empty-state">No user accounts match the current search or role filter.</td>
                </tr>
              ) : null}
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
                <td className="nowrap-cell">{formatDateTime24(hearing.startTime)}</td>
                <td>{hearing.scheduledByUserName || 'System seed'}</td>
                <td><StatusBadge status={hearing.status} /></td>
                <td className="row-actions">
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
