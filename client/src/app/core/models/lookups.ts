import { ApplicantType, RequestStatus, SupportField } from './enums';

export interface LookupOption<T extends string = string> {
  value: T;
  label: string;
}

export interface LookupsDto {
  applicantTypes: LookupOption<ApplicantType>[];
  fields: LookupOption<SupportField>[];
  statuses: LookupOption<RequestStatus>[];
  years: number[];
}
