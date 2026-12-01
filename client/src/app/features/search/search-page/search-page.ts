import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Observable, Subject, catchError, map, of, switchMap, tap } from 'rxjs';
import {
  EMPTY_FILTERS,
  LookupsDto,
  PagedResult,
  NaturalSearchProvider,
  SavedQueryDto,
  SearchFilters,
  SupportRequestDto,
} from '../../../core/models';
import { LookupsApi } from '../../../core/services/lookups-api';
import { SavedQueriesApi } from '../../../core/services/saved-queries-api';
import { SupportRequestsApi } from '../../../core/services/support-requests-api';
import { filterLabels } from '../../../core/utils/filter-labels';
import { FilterForm } from '../filter-form/filter-form';
import { FreeTextQuery, FreeTextState } from '../free-text-query/free-text-query';
import { PageChange, ResultsTable } from '../results-table/results-table';
import { SaveQueryDialog, SaveQueryDialogData } from '../saved-queries/save-query-dialog';
import { SavedQueries } from '../saved-queries/saved-queries';

const DEFAULT_PAGE_SIZE = 20;

/** A search request; both kinds go through one switchMap so a newer search cancels an older one. */
type SearchRequest =
  | { kind: 'filters'; filters: SearchFilters; page: number; pageSize: number }
  | { kind: 'natural'; text: string; pageSize: number };

type SearchOutcome =
  | { kind: 'results'; filters: SearchFilters; results: PagedResult<SupportRequestDto> }
  | {
      kind: 'recognized';
      text: string;
      provider: NaturalSearchProvider;
      filters: SearchFilters;
      results: PagedResult<SupportRequestDto>;
    }
  | { kind: 'unrecognized' }
  | { kind: 'failed' };

@Component({
  selector: 'app-search-page',
  imports: [
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    FilterForm,
    FreeTextQuery,
    ResultsTable,
    SavedQueries,
  ],
  templateUrl: './search-page.html',
  styleUrl: './search-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchPage {
  private readonly lookupsApi = inject(LookupsApi);
  private readonly supportRequestsApi = inject(SupportRequestsApi);
  private readonly savedQueriesApi = inject(SavedQueriesApi);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly lookups = toSignal<LookupsDto | null>(
    this.lookupsApi.getLookups().pipe(catchError(() => of(null))),
    { initialValue: null },
  );

  /** Current values of the filter form (what the user sees). */
  protected readonly filters = signal<SearchFilters>({ ...EMPTY_FILTERS });
  /** Filters of the last successful search; paging uses these. */
  private readonly appliedFilters = signal<SearchFilters>({ ...EMPTY_FILTERS });

  protected readonly page = signal(1);
  protected readonly pageSize = signal(DEFAULT_PAGE_SIZE);
  protected readonly results = signal<SupportRequestDto[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(false);
  protected readonly searchFailed = signal(false);
  protected readonly searched = signal(false);

  /** Original question while the form still holds exactly what it was parsed into; else null. */
  protected readonly lastFreeText = signal<string | null>(null);
  protected readonly freeTextState = signal<FreeTextState>('idle');
  private readonly recognizedFilters = signal<SearchFilters | null>(null);
  protected readonly provider = signal<NaturalSearchProvider | null>(null);
  protected readonly recognizedLabels = computed(() => {
    const filters = this.recognizedFilters();
    return filters ? filterLabels(filters, this.lookups()) : [];
  });

  protected readonly savedQueries = signal<SavedQueryDto[]>([]);
  protected readonly savedQueriesLoading = signal(false);

  private readonly searchRequests = new Subject<SearchRequest>();
  private lastRequest: SearchRequest | null = null;

  constructor() {
    this.searchRequests
      .pipe(
        tap((request) => {
          this.lastRequest = request;
          this.loading.set(true);
        }),
        switchMap((request) => this.execute(request)),
        takeUntilDestroyed(),
      )
      .subscribe((outcome) => this.apply(outcome));

    this.loadSavedQueries();
    this.runSearch({ ...EMPTY_FILTERS }, 1);
  }

  // ---- free text ----

  protected onAsk(text: string): void {
    this.searchRequests.next({ kind: 'natural', text, pageSize: this.pageSize() });
  }

  // ---- filter form ----

  protected onFiltersEdited(filters: SearchFilters): void {
    this.filters.set(filters);
    this.forgetFreeText();
  }

  protected onSearch(filters: SearchFilters): void {
    this.filters.set(filters);
    this.runSearch(filters, 1);
  }

  protected onClear(): void {
    this.filters.set({ ...EMPTY_FILTERS });
    this.forgetFreeText();
    this.runSearch({ ...EMPTY_FILTERS }, 1);
  }

  // ---- results ----

  protected onPageChange(change: PageChange): void {
    const sizeChanged = change.pageSize !== this.pageSize();
    this.pageSize.set(change.pageSize);
    this.runSearch(this.appliedFilters(), sizeChanged ? 1 : change.page);
  }

  protected onRetry(): void {
    if (this.lastRequest) {
      this.searchRequests.next(this.lastRequest);
    }
  }

  // ---- saved queries ----

  protected openSaveDialog(): void {
    const filters = this.filters();
    const freeText = this.lastFreeText();
    const labels = filterLabels(filters, this.lookups());
    const data: SaveQueryDialogData = {
      summary: labels.length > 0 ? labels.join(' · ') : 'כל הבקשות (ללא סינון)',
      freeText,
      save: (name) => this.savedQueriesApi.create({ name, filters, freeText }),
    };

    this.dialog
      .open<SaveQueryDialog, SaveQueryDialogData, SavedQueryDto>(SaveQueryDialog, {
        data,
        width: '420px',
        direction: 'rtl',
        autoFocus: 'first-tabbable',
      })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((created) => {
        if (created) {
          this.snackBar.open(`השאילתה "${created.name}" נשמרה`, 'סגור', {
            duration: 3000,
            direction: 'rtl',
          });
          this.loadSavedQueries();
        }
      });
  }

  protected onRunSavedQuery(query: SavedQueryDto): void {
    const filters = { ...query.filters };
    this.filters.set(filters);
    this.forgetFreeText();
    this.runSearch(filters, 1);
  }

  protected onDeleteSavedQuery(query: SavedQueryDto): void {
    if (!confirm(`למחוק את השאילתה "${query.name}"?`)) {
      return;
    }
    this.savedQueriesApi
      .delete(query.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.snackBar.open(`השאילתה "${query.name}" נמחקה`, 'סגור', {
            duration: 3000,
            direction: 'rtl',
          });
          this.loadSavedQueries();
        },
        // 404 etc. are shown by the interceptor; refresh in case the list is stale.
        error: () => this.loadSavedQueries(),
      });
  }

  // ---- internals ----

  private runSearch(filters: SearchFilters, page: number): void {
    this.searchRequests.next({ kind: 'filters', filters, page, pageSize: this.pageSize() });
  }

  private execute(request: SearchRequest): Observable<SearchOutcome> {
    const outcome$: Observable<SearchOutcome> =
      request.kind === 'filters'
        ? this.supportRequestsApi
            .search(request.filters, request.page, request.pageSize)
            .pipe(map((results) => ({ kind: 'results', filters: request.filters, results })))
        : this.supportRequestsApi
            .naturalSearch({ text: request.text, pageSize: request.pageSize })
            .pipe(
              map((response) =>
                response.recognized
                  ? {
                      kind: 'recognized',
                      text: request.text,
                      provider: response.provider,
                      filters: response.filters,
                      results: response.results,
                    }
                  : { kind: 'unrecognized' },
              ),
            );
    // Errors are shown by the interceptor; keep the stream alive.
    return outcome$.pipe(catchError(() => of<SearchOutcome>({ kind: 'failed' })));
  }

  private apply(outcome: SearchOutcome): void {
    this.loading.set(false);
    switch (outcome.kind) {
      case 'results':
        this.appliedFilters.set(outcome.filters);
        this.showResults(outcome.results);
        break;
      case 'recognized':
        this.filters.set({ ...outcome.filters });
        this.appliedFilters.set(outcome.filters);
        this.lastFreeText.set(outcome.text);
        this.recognizedFilters.set(outcome.filters);
        this.provider.set(outcome.provider);
        this.freeTextState.set('recognized');
        this.showResults(outcome.results);
        break;
      case 'unrecognized':
        // Keep the form and the results unchanged; only show the inline hint.
        this.recognizedFilters.set(null);
        this.provider.set(null);
        this.freeTextState.set('unrecognized');
        break;
      case 'failed':
        this.searchFailed.set(true);
        break;
    }
  }

  private showResults(results: PagedResult<SupportRequestDto>): void {
    this.results.set(results.items);
    this.totalCount.set(results.totalCount);
    this.page.set(results.page);
    this.pageSize.set(results.pageSize);
    this.searchFailed.set(false);
    this.searched.set(true);
  }

  private forgetFreeText(): void {
    this.lastFreeText.set(null);
    this.recognizedFilters.set(null);
    this.provider.set(null);
    this.freeTextState.set('idle');
  }

  private loadSavedQueries(): void {
    this.savedQueriesLoading.set(true);
    this.savedQueriesApi
      .list()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (queries) => {
          this.savedQueries.set(queries);
          this.savedQueriesLoading.set(false);
        },
        error: () => this.savedQueriesLoading.set(false),
      });
  }
}
