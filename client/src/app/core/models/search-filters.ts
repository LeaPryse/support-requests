import { ApplicantType, RequestStatus, SupportField } from './enums';

/** Shared filter shape. `null` means "any". */
export interface SearchFilters {
  applicantType: ApplicantType | null;
  field: SupportField | null;
  status: RequestStatus | null;
  year: number | null;
}

export const EMPTY_FILTERS: SearchFilters = {
  applicantType: null,
  field: null,
  status: null,
  year: null,
};
