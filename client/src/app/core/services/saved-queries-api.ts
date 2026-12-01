import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateSavedQueryRequest, SavedQueryDto } from '../models';

@Injectable({ providedIn: 'root' })
export class SavedQueriesApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/saved-queries';

  list(): Observable<SavedQueryDto[]> {
    return this.http.get<SavedQueryDto[]>(this.baseUrl);
  }

  create(request: CreateSavedQueryRequest): Observable<SavedQueryDto> {
    return this.http.post<SavedQueryDto>(this.baseUrl, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
