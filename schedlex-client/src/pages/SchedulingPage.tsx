import { useMemo, useState, type FormEvent } from 'react';
import { MessageBanner } from '../components/MessageBanner';
import { SectionHeader } from '../components/SectionHeader';
import { StatusBadge } from '../components/StatusBadge';
import type { AppUser, AvailableSlot, CourtCase, FindSlotsResponse, Hearing, SchedulingResult } from '../types';
import { formatDateTime24, formatDateTimeRange24, formatTime24 } from '../utils/dateTime';

interface SchedulingPageProps {
  cases: CourtCase[];
  hearings: Hearing[];
  user: AppUser;
  onFindSlots: (payload: { caseId: number; fromDate: string; toDate: string }) => Promise<FindSlotsResponse>;
  onSchedule: (payload: { caseId: number; courtroomId: number; startTime: string; overrideConflicts?: boolean }) => Promise<SchedulingResult>;
  onConfirm: (id: number) => Promise<void>;
}

export function SchedulingPage({ cases, hearings, user, onFindSlots, onSchedule, onConfirm }: SchedulingPageProps) {
  const [selectedCaseId, setSelectedCaseId] = useState<number>(cases[0]?.id ?? 0);
  const [fromDate, setFromDate] = useState('2026-04-06');
  const [toDate, setToDate] = useState('2026-04-10');
  const [slots, setSlots] = useState<AvailableSlot[]>([]);
  const [suggestedSlots, setSuggestedSlots] = useState<AvailableSlot[]>([]);
  const [selectedSlotKey, setSelectedSlotKey] = useState<string>('');
  const [successMessage, setSuccessMessage] = useState('');
  const [searchMessage, setSearchMessage] = useState('');
  const [error, setError] = useState('');
  const [isFinding, setIsFinding] = useState(false);
  const [isScheduling, setIsScheduling] = useState(false);
  const [overrideConflicts, setOverrideConflicts] = useState(false);

  const selectedCase = useMemo(() => cases.find((item) => item.id === selectedCaseId), [cases, selectedCaseId]);

  const handleFindSlots = async (event: FormEvent) => {
    event.preventDefault();
    setSuccessMessage('');
    setSearchMessage('');
    setError('');
    setSuggestedSlots([]);
    setSelectedSlotKey('');
    setIsFinding(true);

    try {
      const result = await onFindSlots({ caseId: selectedCaseId, fromDate, toDate });
      setSlots(result.slots);
      setSuggestedSlots(result.suggestedSlots ?? []);
      setSearchMessage(result.message ?? '');
    } catch (err) {
      setSlots([]);
      setSuggestedSlots([]);
      setError(getErrorMessage(err));
    } finally {
      setIsFinding(false);
    }
  };

  const handleSchedule = async () => {
    const allSlots = [...slots, ...suggestedSlots];
    const slot = allSlots.find((item) => `${item.courtroomId}-${item.startTime}` === selectedSlotKey);
    if (!slot) {
      setError('Select a suggested slot before scheduling.');
      return;
    }

    setSuccessMessage('');
    setError('');
    setIsScheduling(true);

    try {
      const result = await onSchedule({
        caseId: selectedCaseId,
        courtroomId: slot.courtroomId,
        startTime: slot.startTime,
        overrideConflicts: user.role === 'Admin' && overrideConflicts
      });

      setSuccessMessage(result.message);
      setSearchMessage('');
      setSlots([]);
      setSuggestedSlots([]);
      setSelectedSlotKey('');
    } catch (err) {
      setError(`Conflict warning: ${getErrorMessage(err)}`);
    } finally {
      setIsScheduling(false);
    }
  };

  return (
    <div className="page-stack">
      <SectionHeader title="Scheduling" subtitle="Find the earliest valid court hearing slots and confirm one with conflict revalidation." />

      {successMessage ? <MessageBanner variant="success" message={successMessage} /> : null}
      {error ? <MessageBanner variant="error" message={error} /> : null}
      {!error && searchMessage ? <MessageBanner variant="info" message={searchMessage} /> : null}

      <section className="content-grid two-column">
        <form className="panel form-panel" onSubmit={handleFindSlots}>
          <h3>Find Available Slots</h3>
          <label>
            Court Case
            <select value={selectedCaseId} onChange={(event) => setSelectedCaseId(Number(event.target.value))}>
              {cases.map((courtCase) => (
                <option key={courtCase.id} value={courtCase.id}>
                  {courtCase.caseNumber} - {courtCase.title}
                </option>
              ))}
            </select>
          </label>
          <label>
            From Date
            <input type="date" value={fromDate} onChange={(event) => setFromDate(event.target.value)} required />
          </label>
          <label>
            To Date
            <input type="date" value={toDate} onChange={(event) => setToDate(event.target.value)} required />
          </label>

          {selectedCase ? (
            <div className="info-card">
              <strong>{selectedCase.caseNumber}</strong>
              <p>{selectedCase.title}</p>
              <p>Duration: {selectedCase.durationMinutes} minutes</p>
              <p>
                Team: {selectedCase.judgeName}, {selectedCase.prosecutorName}, {selectedCase.defenderNamesDisplay}
              </p>
            </div>
          ) : null}

          <button className="primary-button" type="submit" disabled={isFinding}>
            {isFinding ? 'Searching...' : 'Find Available Slots'}
          </button>
        </form>

        <div className="panel">
          <h3>Suggested Slots</h3>
          {slots.length === 0 && suggestedSlots.length === 0 ? <p className="empty-state">Run a search to see recommended hearing slots.</p> : null}
          <div className="slot-list">
            {slots.map((slot) => {
              const key = `${slot.courtroomId}-${slot.startTime}`;
              return (
                <button
                  key={key}
                  type="button"
                  className={selectedSlotKey === key ? 'slot-card selected' : 'slot-card'}
                  onClick={() => setSelectedSlotKey(key)}
                >
                  <strong>{formatDateTime24(slot.startTime)}</strong>
                  <span>{slot.courtroomName}</span>
                  <small>
                    Ends at {formatTime24(slot.endTime)}
                  </small>
                </button>
              );
            })}
          </div>
          {suggestedSlots.length > 0 ? (
            <>
              <h4>Nearest Available Slots</h4>
              <div className="slot-list">
                {suggestedSlots.map((slot) => {
                  const key = `${slot.courtroomId}-${slot.startTime}`;
                  return (
                    <button
                      key={key}
                      type="button"
                      className={selectedSlotKey === key ? 'slot-card selected' : 'slot-card'}
                      onClick={() => setSelectedSlotKey(key)}
                    >
                      <strong>{formatDateTime24(slot.startTime)}</strong>
                      <span>{slot.courtroomName}</span>
                      <small>Ends at {formatTime24(slot.endTime)}</small>
                    </button>
                  );
                })}
              </div>
            </>
          ) : null}
          {user.role === 'Admin' ? (
            <label className="inline-check">
              <input
                type="checkbox"
                checked={overrideConflicts}
                onChange={(event) => setOverrideConflicts(event.target.checked)}
              />
              Admin override if conflicts are detected
            </label>
          ) : null}
          <button
            className="primary-button"
            type="button"
            disabled={!selectedSlotKey || isScheduling}
            onClick={handleSchedule}
          >
            {isScheduling ? 'Scheduling...' : 'Schedule Hearing'}
          </button>
        </div>
      </section>

      <section className="panel">
        <h3>Scheduled Hearings</h3>
        <table className="data-table">
          <thead>
            <tr>
              <th>Case</th>
              <th>When</th>
              <th>Courtroom</th>
              <th>Status</th>
              <th />
            </tr>
          </thead>
          <tbody>
            {hearings.map((hearing) => (
              <tr key={hearing.id}>
                <td>
                  <strong>{hearing.caseNumber}</strong>
                  <div>{hearing.caseTitle}</div>
                </td>
                <td>{formatDateTimeRange24(hearing.startTime, hearing.endTime)}</td>
                <td>{hearing.courtroomName}</td>
                <td>
                  <StatusBadge status={hearing.status} />
                </td>
                <td className="row-actions">
                  {hearing.canConfirm ? (
                    <button className="ghost-button" type="button" onClick={() => void onConfirm(hearing.id)}>
                      Confirm
                    </button>
                  ) : null}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
    </div>
  );
}

function getErrorMessage(error: unknown) {
  return error instanceof Error ? error.message : 'Something went wrong.';
}
