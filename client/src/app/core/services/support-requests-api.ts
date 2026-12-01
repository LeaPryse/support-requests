import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  NaturalSearchRequest,
  NaturalSearchResponse,
  PagedResult,
  SearchFilters,
  SupportRequestDto,
} from '../models';

@Injectable({ providedIn: 'root' })
export class SupportRequestsApi {
  private readonly http = inject(HttpClient);

  /** GET /api/support-requests - null filters are omitted from the query string. */
  search(
    filters: SearchFilters,
    page: number,
    pageSize: number,
  ): Observable<PagedResult<SupportRequestDto>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (filters.applicantType !== null) params = params.set('applicantType', filters.applicantType);
    if (filters.field !== null) params = params.set('field', filters.field);
    if (filters.status !== null) params = params.set('status', filters.status);
    if (filters.year !== null) params = params.set('year', filters.year);

    return this.http.get<PagedResult<SupportRequestDto>>('/api/support-requests', { params });
  }

  /** POST /api/search/natural - parse free text and get page 1 of the results. */
  naturalSearch(request: NaturalSearchRequest): Observable<NaturalSearchResponse> {
    return this.http.post<NaturalSearchResponse>('/api/search/natural', request);
  }
}
