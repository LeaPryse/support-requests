import { SearchFilters } from './search-filters';
import { PagedResult, SupportRequestDto } from './support-request';

export type NaturalSearchProvider = 'keyword' | 'llm';

export interface NaturalSearchRequest {
  text: string;
  /** Defaults to 20 on the server. */
  pageSize?: number;
}

export interface NaturalSearchResponse {
  filters: SearchFilters;
  recognized: boolean;
  /** Which parser produced the filters ("keyword" is also returned when the LLM failed). */
  provider: NaturalSearchProvider;
  results: PagedResult<SupportRequestDto>;
}
