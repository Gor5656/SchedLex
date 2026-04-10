import { api } from './client';
import type {
  AvailabilityBlock,
  AuthResponse,
  AvailableSlot,
  CourtCase,
  Courtroom,
  CourtroomAvailability,
  Hearing,
  Participant,
  SchedulingResult,
  AppUser
} from '../types';

export const schedlexApi = {
  login: (payload: { email: string; password: string }) => api.post<AuthResponse>('/auth/login', payload),
  getMe: () => api.get<AppUser>('/account/me'),
  updateLogin: (payload: { fullName: string; email: string }) => api.put<AppUser>('/account/update-login', payload),
  changePassword: (payload: { currentPassword: string; newPassword: string }) => api.put<AppUser>('/account/change-password', payload),
  getUsers: () => api.get<AppUser[]>('/admin/users'),
  createUser: (payload: { fullName: string; email: string; password: string; role: string; participantId?: number; isActive: boolean; mustChangePassword: boolean }) =>
    api.post<AppUser>('/admin/users', payload),
  updateUser: (id: number, payload: { fullName: string; email: string; role: string; participantId?: number; isActive: boolean; mustChangePassword: boolean }) =>
    api.put<AppUser>(`/admin/users/${id}`, payload),
  updateUserRole: (id: number, role: string) => api.put<AppUser>(`/admin/users/${id}/role`, { role }),
  resetUserPassword: (id: number, temporaryPassword: string) =>
    api.post<AppUser>(`/admin/users/${id}/reset-password`, { temporaryPassword, mustChangePassword: true }),
  deactivateUser: (id: number) => api.delete(`/admin/users/${id}`),

  getParticipants: () => api.get<Participant[]>('/participants'),
  createParticipant: (payload: Omit<Participant, 'id'>) => api.post<Participant>('/participants', payload),
  updateParticipant: (id: number, payload: Omit<Participant, 'id'>) => api.put<Participant>(`/participants/${id}`, payload),
  deleteParticipant: (id: number) => api.delete(`/participants/${id}`),

  getCases: () => api.get<CourtCase[]>('/courtcases'),
  createCase: (payload: Omit<CourtCase, 'id' | 'judgeName' | 'prosecutorName' | 'defenderNames' | 'defenderNamesDisplay'>) =>
    api.post<CourtCase>('/courtcases', payload),
  updateCase: (id: number, payload: Omit<CourtCase, 'id' | 'judgeName' | 'prosecutorName' | 'defenderNames' | 'defenderNamesDisplay'>) =>
    api.put<CourtCase>(`/courtcases/${id}`, payload),
  updateCaseParticipants: (id: number, payload: { judgeId: number; prosecutorId: number; defenderIds: number[] }) =>
    api.put<CourtCase>(`/cases/${id}/participants`, payload),
  addCaseDefender: (id: number, defenderId: number) => api.post<CourtCase>(`/cases/${id}/defenders`, { defenderId }),
  removeCaseDefender: (id: number, defenderId: number) => api.delete(`/cases/${id}/defenders/${defenderId}`),
  deleteCase: (id: number) => api.delete(`/courtcases/${id}`),

  getCourtrooms: () => api.get<Courtroom[]>('/courtrooms'),
  createCourtroom: (payload: Omit<Courtroom, 'id'>) => api.post<Courtroom>('/courtrooms', payload),
  updateCourtroom: (id: number, payload: Omit<Courtroom, 'id'>) => api.put<Courtroom>(`/courtrooms/${id}`, payload),
  deleteCourtroom: (id: number) => api.delete(`/courtrooms/${id}`),

  getAvailability: () => api.get<AvailabilityBlock[]>('/availabilityblocks'),
  createAvailability: (payload: Omit<AvailabilityBlock, 'id' | 'participantName' | 'participantRole'>) =>
    api.post<AvailabilityBlock>('/availabilityblocks', payload),
  updateAvailability: (id: number, payload: Omit<AvailabilityBlock, 'id' | 'participantName' | 'participantRole'>) =>
    api.put<AvailabilityBlock>(`/availabilityblocks/${id}`, payload),
  deleteAvailability: (id: number) => api.delete(`/availabilityblocks/${id}`),

  getDefenderHearings: () => api.get<Hearing[]>('/defender/hearings'),
  getDefenderAvailability: () => api.get<AvailabilityBlock[]>('/defender/availability'),
  createDefenderAvailability: (payload: { startTime: string; endTime: string; reason: string }) =>
    api.post<AvailabilityBlock>('/defender/availability', payload),
  updateDefenderAvailability: (id: number, payload: { startTime: string; endTime: string; reason: string }) =>
    api.put<AvailabilityBlock>(`/defender/availability/${id}`, payload),
  deleteDefenderAvailability: (id: number) => api.delete(`/defender/availability/${id}`),

  getCourtroomAvailability: () => api.get<CourtroomAvailability[]>('/courtroom-availability'),
  createCourtroomAvailability: (payload: Omit<CourtroomAvailability, 'id' | 'courtroomName'>) =>
    api.post<CourtroomAvailability>('/courtroom-availability', payload),
  deleteCourtroomAvailability: (id: number) => api.delete(`/courtroom-availability/${id}`),

  getHearings: () => api.get<Hearing[]>('/hearings'),
  findSlots: (payload: { caseId: number; fromDate: string; toDate: string }) =>
    api.post<AvailableSlot[]>('/scheduling/find-slots', payload),
  scheduleHearing: (payload: { caseId: number; courtroomId: number; startTime: string; overrideConflicts?: boolean }) =>
    api.post<SchedulingResult>('/scheduling/schedule-hearing', payload),
  approveHearing: (id: number) => api.post<{ message: string }>(`/admin/hearings/${id}/approve`, {}),
  cancelHearing: (id: number) => api.post<{ message: string }>(`/admin/hearings/${id}/cancel`, {})
};
