import type { AdminProposalDetailDto } from "@/features/proposals/types/proposals.types";

export type OperationDomain = "students" | "supervisors" | "proposals" | "assignments";
export type ProposalStatus = "PendingReview" | "Approved" | "Rejected";
export type RecordChange = "activate" | "deactivate" | "capacity" | "assign";
export type Change = RecordChange | "approve" | "reject";
export interface OperationFilters {
  status?: ProposalStatus;
  department?: string;
  academicYear?: string;
  isActive?: boolean;
  hasCapacity?: boolean;
}
export interface OperationListContent {
  title: string;
  description: string;
  columns: readonly [string, ...string[]];
}
export interface Entry {
  id: string;
  title: string;
  cells: readonly string[];
  secondary?: string;
  fields?: RecordField[];
}
export interface Listing {
  items: Entry[];
  totalCount: number;
  totalPages: number;
}
export type RecordField = [label: string, value: string];
export interface RecordAction {
  change: RecordChange;
  targetId: string;
  targetTitle: string;
  label: string;
}
export interface RecordSectionItem {
  id: string;
  title: string;
  fields: RecordField[];
  action?: RecordAction;
}
export interface RecordSection {
  title: string;
  records: RecordSectionItem[];
  empty: string;
}
export interface Detail {
  title: string;
  fields: RecordField[];
  actions: RecordChange[];
  sections?: RecordSection[];
  proposal?: AdminProposalDetailDto;
  capacity?: { assigned: number; maximum: number };
}
