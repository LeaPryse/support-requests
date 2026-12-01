import { ApplicantType, RequestStatus, SupportField } from './enums';

export interface SupportRequestDto {
  id: number;
  requestNumber: string;
  organizationName: string;
  applicantType: ApplicantType;
  field: SupportField;
  status: RequestStatus;
  year: number;
  requestedAmount: number;
  /** Non-null only when status = Approved. */
  approvedAmount: number | null;
  /** Calendar date, yyyy-MM-dd. */
  submittedAt: string;
  description: string | null;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}
