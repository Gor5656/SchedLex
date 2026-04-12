import type { PropsWithChildren } from 'react';
import type { AppUser } from '../types';

export type PageKey = 'dashboard' | 'admin' | 'participants' | 'cases' | 'courtrooms' | 'availability' | 'courtroomAvailability' | 'scheduling' | 'myAvailability' | 'myHearings' | 'account';

interface LayoutProps extends PropsWithChildren {
  activePage: PageKey;
  onNavigate: (page: PageKey) => void;
  user: AppUser;
  onLogout: () => void;
}

const navItems: Array<{ key: PageKey; label: string }> = [
  { key: 'dashboard', label: 'Dashboard' },
  { key: 'admin', label: 'Admin Panel' },
  { key: 'participants', label: 'Participants' },
  { key: 'cases', label: 'Cases' },
  { key: 'courtrooms', label: 'Courtrooms' },
  { key: 'availability', label: 'Availability' },
  { key: 'courtroomAvailability', label: 'Room Availability' },
  { key: 'scheduling', label: 'Scheduling' },
  { key: 'myAvailability', label: 'My Availability' },
  { key: 'myHearings', label: 'My Hearings' },
  { key: 'account', label: 'Account Settings' }
];

export function Layout({ activePage, onNavigate, user, onLogout, children }: LayoutProps) {
  const visibleItems = navItems.filter((item) => {
    if (user.role === 'Defender') {
      return item.key === 'myAvailability' || item.key === 'myHearings' || item.key === 'account';
    }

    if (item.key === 'myAvailability' || item.key === 'myHearings') {
      return false;
    }

    if (item.key === 'admin') {
      return user.role === 'Admin';
    }

    if (item.key === 'availability') {
      return true;
    }

    if (item.key === 'courtroomAvailability') {
      return user.role === 'Admin' || user.role === 'Assistant';
    }

    if (item.key === 'scheduling') {
      return user.role === 'Assistant' || user.role === 'Judge';
    }

    return true;
  });

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-badge">SL</span>
          <div>
            <h1>SchedLex</h1>
            <p>Court Scheduling MVP</p>
          </div>
        </div>

        <div className="user-card">
          <strong>{user.fullName}</strong>
          <span>{user.role}</span>
          <button type="button" className="nav-item logout-button" onClick={onLogout}>
            Sign out
          </button>
        </div>

        <nav className="nav-list">
          {visibleItems.map((item) => (
            <button
              key={item.key}
              className={item.key === activePage ? 'nav-item active' : 'nav-item'}
              onClick={() => onNavigate(item.key)}
            >
              {item.label}
            </button>
          ))}
        </nav>
      </aside>

      <main className="content-area">{children}</main>
    </div>
  );
}
