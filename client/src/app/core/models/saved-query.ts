import { SearchFilters } from './search-filters';

export interface SavedQueryDto {
  id: number;
  name: string;
  filters: SearchFilters;
  freeText: string | null;
  /** ISO-8601 UTC, e.g. 2026-12-01T10:00:00Z. */
  createdAt: string;
}

export interface CreateSavedQueryRequest {
  name: string;
  filters: SearchFilters;
  freeText?: string | null;
}
