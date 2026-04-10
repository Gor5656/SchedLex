import { useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';

interface LoginPageProps {
  onLogin: (email: string, password: string) => Promise<void>;
}

export function LoginPage({ onLogin }: LoginPageProps) {
  const [email, setEmail] = useState('admin@schedlex.local');
  const [password, setPassword] = useState('Admin123!');
  const [error, setError] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setError('');
    setIsLoading(true);

    try {
      await onLogin(email, password);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Login failed.');
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <main className="login-page">
      <form className="panel login-panel" onSubmit={submit}>
        <div className="brand dark">
          <span className="brand-badge">SL</span>
          <div>
            <h1>SchedLex</h1>
            <p>Role-based court scheduling</p>
          </div>
        </div>

        {error ? <MessageBanner variant="error" message={error} /> : null}

        <label>
          Email
          <input value={email} onChange={(event) => setEmail(event.target.value)} />
        </label>
        <label>
          Password
          <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} />
        </label>
        <button className="primary-button" type="submit" disabled={isLoading}>
          {isLoading ? 'Signing in...' : 'Sign in'}
        </button>

        <div className="demo-accounts">
          <strong>Demo accounts</strong>
          <span>admin@schedlex.local / Admin123!</span>
          <span>judge@schedlex.local / Judge123!</span>
          <span>assistant@schedlex.local / Assistant123!</span>
          <span>defender.ava@schedlex.local / Defender2026!</span>
          <span>defender.michael@schedlex.local / Defender2026!</span>
        </div>
      </form>
    </main>
  );
}
