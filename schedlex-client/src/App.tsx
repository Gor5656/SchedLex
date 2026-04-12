import { useEffect, useState } from 'react';
import { Layout, type PageKey } from './components/Layout';
import { MessageBanner } from './components/MessageBanner';
import { schedlexApi } from './api/schedlexApi';
import { setAuthToken } from './api/client';
import { toApiLocalDateTime } from './utils/dateTime';
import type {
  AvailabilityBlock,
  AssignableUser,
  AvailableSlot,
  AppUser,
  CourtCase,
  Courtroom,
  DashboardData,
  DefenderData,
  FindSlotsResponse,
  Hearing,
  Participant,
  SchedulingResult
} from './types';
import { DashboardPage } from './pages/DashboardPage';
import { ParticipantsPage } from './pages/ParticipantsPage';
import { CasesPage } from './pages/CasesPage';
import { CourtroomsPage } from './pages/CourtroomsPage';
import { AvailabilityPage } from './pages/AvailabilityPage';
import { SchedulingPage } from './pages/SchedulingPage';
import { LoginPage } from './pages/LoginPage';
import { AdminPage } from './pages/AdminPage';
import { CourtroomAvailabilityPage } from './pages/CourtroomAvailabilityPage';
import { DefenderAvailabilityPage } from './pages/DefenderAvailabilityPage';
import { DefenderHearingsPage } from './pages/DefenderHearingsPage';
import { AccountSettingsPage } from './pages/AccountSettingsPage';

const emptyData: DashboardData = {
  participants: [],
  assignableUsers: [],
  courtCases: [],
  courtrooms: [],
  availabilityBlocks: [],
  courtroomAvailability: [],
  hearings: []
};

const emptyDefenderData: DefenderData = {
  availabilityBlocks: [],
  hearings: []
};

export default function App() {
  const [activePage, setActivePage] = useState<PageKey>('dashboard');
  const [data, setData] = useState<DashboardData>(emptyData);
  const [defenderData, setDefenderData] = useState<DefenderData>(emptyDefenderData);
  const [user, setUser] = useState<AppUser | null>(() => {
    const stored = localStorage.getItem('schedlex_user');
    return stored ? JSON.parse(stored) as AppUser : null;
  });
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (user) {
      void loadAll();
    } else {
      setIsLoading(false);
    }
  }, [user]);

  const loadAll = async () => {
    try {
      setIsLoading(true);
      setError('');

      if (user?.mustChangePassword) {
        setActivePage('account');
        return;
      }

      if (user?.role === 'Defender') {
        const [availabilityBlocks, hearings] = await Promise.all([
          schedlexApi.getDefenderAvailability(),
          schedlexApi.getDefenderHearings()
        ]);

        setDefenderData({ availabilityBlocks, hearings });
        setActivePage((current) => current === 'myAvailability' ? current : 'myHearings');
        return;
      }

      const [participants, assignableUsers, courtCases, courtrooms, availabilityBlocks, courtroomAvailability, hearings] = await Promise.all([
        schedlexApi.getParticipants(),
        schedlexApi.getAssignableUsers(),
        schedlexApi.getCases(),
        schedlexApi.getCourtrooms(),
        schedlexApi.getAvailability(),
        schedlexApi.getCourtroomAvailability(),
        schedlexApi.getHearings()
      ]);

      setData({
        participants,
        assignableUsers,
        courtCases,
        courtrooms,
        availabilityBlocks,
        courtroomAvailability,
        hearings
      });
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  };

  const wrapRefresh = async (action: Promise<unknown>) => {
    await action;
    await loadAll();
  };

  const wrapDefenderRefresh = async (action: Promise<unknown>) => {
    await action;
    await loadAll();
  };

  const handleFindSlots = async (payload: { caseId: number; fromDate: string; toDate: string }): Promise<FindSlotsResponse> =>
    schedlexApi.findSlots(payload);

  const handleSchedule = async (payload: { caseId: number; courtroomId: number; startTime: string; overrideConflicts?: boolean }): Promise<SchedulingResult> => {
    const result = await schedlexApi.scheduleHearing(payload);
    await loadAll();
    return result;
  };

  const handleLogin = async (email: string, password: string) => {
    const result = await schedlexApi.login({ email, password });
    setAuthToken(result.token);
    localStorage.setItem('schedlex_user', JSON.stringify(result.user));
    setUser(result.user);
    setActivePage(result.user.mustChangePassword ? 'account' : 'dashboard');
  };

  const updateStoredUser = (updatedUser: AppUser) => {
    localStorage.setItem('schedlex_user', JSON.stringify(updatedUser));
    setUser(updatedUser);
    return updatedUser;
  };

  const handleLogout = () => {
    setAuthToken('');
    localStorage.removeItem('schedlex_user');
    setUser(null);
    setData(emptyData);
    setDefenderData(emptyDefenderData);
  };

  if (!user) {
    return <LoginPage onLogin={handleLogin} />;
  }

  const currentUser = user;

  return (
    <Layout activePage={activePage} onNavigate={setActivePage} user={currentUser} onLogout={handleLogout}>
      <div className="page-stack">
        {error ? <MessageBanner variant="error" message={error} /> : null}
        {isLoading ? <div className="panel loading-panel">Loading demo data...</div> : renderPage()}
      </div>
    </Layout>
  );

  function renderPage() {
    switch (activePage) {
      case 'dashboard':
        if (currentUser.role === 'Defender') {
          return <DefenderHearingsPage hearings={defenderData.hearings} />;
        }

        return <DashboardPage data={data} />;
      case 'account':
        return (
          <AccountSettingsPage
            user={currentUser}
            onUpdateLogin={async (payload) => updateStoredUser(await schedlexApi.updateLogin(payload))}
            onChangePassword={async (payload) => updateStoredUser(await schedlexApi.changePassword(payload))}
          />
        );
      case 'myHearings':
        return <DefenderHearingsPage hearings={defenderData.hearings} />;
      case 'myAvailability':
        return (
          <DefenderAvailabilityPage
            blocks={defenderData.availabilityBlocks}
            onCreate={(payload) => wrapDefenderRefresh(schedlexApi.createDefenderAvailability(payload))}
            onUpdate={(id, payload) => wrapDefenderRefresh(schedlexApi.updateDefenderAvailability(id, payload))}
            onDelete={(id) => wrapDefenderRefresh(schedlexApi.deleteDefenderAvailability(id))}
          />
        );
      case 'admin':
        return currentUser.role === 'Admin' ? (
          <AdminPage
            hearings={data.hearings}
            currentUserId={currentUser.id}
            onCancel={(id) => wrapRefresh(schedlexApi.cancelHearing(id))}
            loadUsers={schedlexApi.getUsers}
            createUser={(payload) => wrapRefresh(schedlexApi.createUser(payload))}
            updateUser={(id, payload) => wrapRefresh(schedlexApi.updateUser(id, payload))}
            resetPassword={(id, temporaryPassword) => wrapRefresh(schedlexApi.resetUserPassword(id, temporaryPassword))}
            deactivateUser={(id) => wrapRefresh(schedlexApi.deactivateUser(id))}
          />
        ) : null;
      case 'participants':
        return (
          <ParticipantsPage
            participants={data.participants}
            onCreate={(payload) => wrapRefresh(schedlexApi.createParticipant(payload))}
            onDelete={(id) => wrapRefresh(schedlexApi.deleteParticipant(id))}
          />
        );
      case 'cases':
        return (
          <CasesPage
            cases={data.courtCases}
            users={data.assignableUsers}
            onCreate={(payload) => wrapRefresh(schedlexApi.createCase(payload))}
            onUpdate={(id, payload) => wrapRefresh(schedlexApi.updateCase(id, payload))}
            onDelete={(id) => wrapRefresh(schedlexApi.deleteCase(id))}
          />
        );
      case 'courtrooms':
        return (
          <CourtroomsPage
            courtrooms={data.courtrooms}
            onCreate={(payload) => wrapRefresh(schedlexApi.createCourtroom(payload))}
            onDelete={(id) => wrapRefresh(schedlexApi.deleteCourtroom(id))}
          />
        );
      case 'availability':
        return (
          <AvailabilityPage
            blocks={data.availabilityBlocks}
            onCreate={(payload) => wrapRefresh(schedlexApi.createAvailability(normalizeAvailabilityPayload(payload)))}
            onDelete={(id) => wrapRefresh(schedlexApi.deleteAvailability(id))}
          />
        );
      case 'courtroomAvailability':
        return (
          <CourtroomAvailabilityPage
            blocks={data.courtroomAvailability}
            courtrooms={data.courtrooms}
            onCreate={(payload) => wrapRefresh(schedlexApi.createCourtroomAvailability(normalizeCourtroomAvailabilityPayload(payload)))}
            onDelete={(id) => wrapRefresh(schedlexApi.deleteCourtroomAvailability(id))}
          />
        );
      case 'scheduling':
        return currentUser.role === 'Assistant' || currentUser.role === 'Judge' ? (
          <SchedulingPage
            cases={data.courtCases}
            hearings={data.hearings}
            user={currentUser}
            onFindSlots={handleFindSlots}
            onSchedule={handleSchedule}
            onConfirm={(id) => wrapRefresh(schedlexApi.confirmHearing(id))}
          />
        ) : null;
      default:
        return null;
    }
  }
}

function normalizeCourtroomAvailabilityPayload(payload: { courtroomId: number; startTime: string; endTime: string; reason: string }) {
  return {
    ...payload,
    startTime: toApiLocalDateTime(payload.startTime),
    endTime: toApiLocalDateTime(payload.endTime)
  };
}

function normalizeAvailabilityPayload(
  payload: { startTime: string; endTime: string; reason: string }
) {
  return {
    ...payload,
    startTime: toApiLocalDateTime(payload.startTime),
    endTime: toApiLocalDateTime(payload.endTime)
  };
}

function getErrorMessage(error: unknown) {
  return error instanceof Error ? error.message : 'Something went wrong.';
}
