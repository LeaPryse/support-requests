import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';
import { LookupsDto } from '../models';

@Injectable({ providedIn: 'root' })
export class LookupsApi {
  private readonly http = inject(HttpClient);

  /** Lookups never change at runtime: fetched once and replayed to every subscriber. */
  private readonly lookups$ = this.http.get<LookupsDto>('/api/lookups').pipe(shareReplay(1));

  getLookups(): Observable<LookupsDto> {
    return this.lookups$;
  }
}
