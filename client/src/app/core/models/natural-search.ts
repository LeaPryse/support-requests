import { SearchFilters } from './search-filters';
import { PagedResult, SupportRequestDto } from './support-request';

export interface NaturalSearchRequest {
  text: string;
  /** Defaults to 20 on the server. */
  pageSize?: number;
}

export interface NaturalSearchResponse {
  filters: SearchFilters;
  recognized: boolean;
  /** Lowercase provider id, e.g. "keyword". */
  provider: string;
  results: PagedResult<SupportRequestDto>;
}
