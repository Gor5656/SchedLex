import { useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import type { AppUser } from '../types';

interface AccountSettingsPageProps {
  user: AppUser;
  onUpdateLogin: (payload: { fullName: string; email: string }) => Promise<AppUser>;
  onChangePassword: (payload: { currentPassword: string; newPassword: string }) => Promise<AppUser>;
}

export function AccountSettingsPage({ user, onUpdateLogin, onChangePassword }: AccountSettingsPageProps) {
  const [profile, setProfile] = useState({ fullName: user.fullName, email: user.email });
  const [passwordForm, setPasswordForm] = useState({ currentPassword: '', newPassword: '', confirmPassword: '' });
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const updateLogin = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    try {
      await onUpdateLogin(profile);
      setMessage('Account details updated.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not update account.');
    }
  };

  const changePassword = async (event: FormEvent) => {
    event.preventDefault();
    setMessage('');
    setError('');

    if (passwordForm.newPassword !== passwordForm.confirmPassword) {
      setError('New password and confirmation do not match.');
      return;
    }

    try {
      await onChangePassword({
        currentPassword: passwordForm.currentPassword,
        newPassword: passwordForm.newPassword
      });
      setPasswordForm({ currentPassword: '', newPassword: '', confirmPassword: '' });
      setMessage('Password changed successfully.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not change password.');
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Account Settings" subtitle="Manage your own login details and password." />
      {user.mustChangePassword ? (
        <MessageBanner variant="info" message="Please change your temporary password before continuing." />
      ) : null}
      {message ? <MessageBanner variant="success" message={message} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={updateLogin}>
          <h3>Profile</h3>
          <div className="info-card">
            <strong>Role</strong>
            <p>{user.role}</p>
          </div>
          <label>
            Full Name
            <input value={profile.fullName} onChange={(event) => setProfile({ ...profile, fullName: event.target.value })} required />
          </label>
          <label>
            Email / Login
            <input type="email" value={profile.email} onChange={(event) => setProfile({ ...profile, email: event.target.value })} required />
          </label>
          <button className="primary-button" type="submit">Update Login</button>
        </form>

        <form className="panel form-panel" onSubmit={changePassword}>
          <h3>Change Password</h3>
          <label>
            Current Password
            <input type="password" value={passwordForm.currentPassword} onChange={(event) => setPasswordForm({ ...passwordForm, currentPassword: event.target.value })} required />
          </label>
          <label>
            New Password
            <input type="password" minLength={6} value={passwordForm.newPassword} onChange={(event) => setPasswordForm({ ...passwordForm, newPassword: event.target.value })} required />
          </label>
          <label>
            Confirm New Password
            <input type="password" minLength={6} value={passwordForm.confirmPassword} onChange={(event) => setPasswordForm({ ...passwordForm, confirmPassword: event.target.value })} required />
          </label>
          <button className="primary-button" type="submit">Change Password</button>
        </form>
      </section>
    </div>
  );
}
