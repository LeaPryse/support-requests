// String-literal unions mirroring the enums in docs/API.md (section 2).
export type ApplicantType = 'NonProfit' | 'LocalAuthority' | 'Association' | 'CulturalInstitution';

export type SupportField = 'Culture' | 'Sport' | 'Museums' | 'Libraries';

export type RequestStatus = 'Submitted' | 'InReview' | 'Approved' | 'Rejected';
