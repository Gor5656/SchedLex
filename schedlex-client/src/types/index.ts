export type ParticipantRole = 'Judge' | 'Prosecutor' | 'Defender';
export type CasePriority = 'Low' | 'Medium' | 'High';
export type HearingStatus = 'Scheduled' | 'PendingReview' | 'Approved' | 'Rejected' | 'Completed' | 'Cancelled' | 'Conflict';
export type UserRole = 'Admin' | 'Judge' | 'Assistant' | 'Defender' | 'Prosecutor';

export interface Participant {
  id: number;
  fullName: string;
  role: ParticipantRole;
}

export interface CourtCase {
  id: number;
  caseNumber: string;
  title: string;
  durationMinutes: number;
  priority: CasePriority;
  judgeId: number;
  prosecutorId: number;
  defenderIds: number[];
  judgeName: string;
  prosecutorName: string;
  defenderNames: string[];
  defenderNamesDisplay: string;
}

export interface Courtroom {
  id: number;
  name: string;
  capacity: number;
}

export interface AvailabilityBlock {
  id: number;
  userId: number;
  userName: string;
  userRole: string;
  startTime: string;
  endTime: string;
  reason: string;
}

export interface Hearing {
  id: number;
  canConfirm: boolean;
  caseId: number;
  caseTitle: string;
  caseNumber: string;
  courtroomId: number;
  courtroomName: string;
  startTime: string;
  endTime: string;
  status: HearingStatus;
  scheduledByUserId?: number;
  scheduledByUserName: string;
  reviewedByUserId?: number;
  reviewedByUserName: string;
  reviewNotes: string;
  createdAt: string;
  reviewedAt?: string;
}

export interface AvailableSlot {
  courtroomId: number;
  courtroomName: string;
  startTime: string;
  endTime: string;
}

export interface FindSlotsResponse {
  slots: AvailableSlot[];
  message?: string | null;
  suggestedSlots: AvailableSlot[];
}

export interface SchedulingResult {
  success: boolean;
  message: string;
  hearing?: Hearing;
}

export interface AppUser {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  mustChangePassword: boolean;
  createdAt: string;
}

export interface AssignableUser {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
}

export interface AuthResponse {
  token: string;
  user: AppUser;
}

export interface CourtroomAvailability {
  id: number;
  courtroomId: number;
  courtroomName: string;
  startTime: string;
  endTime: string;
  reason: string;
}

export interface DashboardData {
  participants: Participant[];
  assignableUsers: AssignableUser[];
  courtCases: CourtCase[];
  courtrooms: Courtroom[];
  availabilityBlocks: AvailabilityBlock[];
  courtroomAvailability: CourtroomAvailability[];
  hearings: Hearing[];
}

export interface DefenderData {
  availabilityBlocks: AvailabilityBlock[];
  hearings: Hearing[];
}
