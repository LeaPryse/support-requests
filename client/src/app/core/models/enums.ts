// String-literal unions mirroring the server enums (server/SupportRequests.Api/Domain).
export type ApplicantType = 'NonProfit' | 'LocalAuthority' | 'Association' | 'CulturalInstitution';

export type SupportField = 'Culture' | 'Sport' | 'Museums' | 'Libraries';

export type RequestStatus = 'Submitted' | 'InReview' | 'Approved' | 'Rejected';
