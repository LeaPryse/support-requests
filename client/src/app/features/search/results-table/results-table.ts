import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { LookupsDto, SupportRequestDto } from '../../../core/models';
import { LookupLabelPipe } from '../../../core/pipes/lookup-label-pipe';

export interface PageChange {
  page: number;
  pageSize: number;
}

@Component({
  selector: 'app-results-table',
  imports: [
    MatTableModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatButtonModule,
    MatIconModule,
    CurrencyPipe,
    DatePipe,
    LookupLabelPipe,
  ],
  templateUrl: './results-table.html',
  styleUrl: './results-table.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResultsTable {
  readonly items = input.required<SupportRequestDto[]>();
  readonly totalCount = input.required<number>();
  /** 1-based page number (as in the API). */
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly lookups = input<LookupsDto | null>(null);
  readonly loading = input(false);
  /** True when the last search failed (results may be stale or missing). */
  readonly failed = input(false);
  /** Becomes true after the first completed search; avoids an "empty" flash on load. */
  readonly searched = input(false);

  readonly pageChange = output<PageChange>();
  readonly retry = output<void>();

  protected readonly pageSizeOptions = [10, 20, 50, 100];
  protected readonly columns = [
    'requestNumber',
    'organizationName',
    'applicantType',
    'field',
    'status',
    'year',
    'requestedAmount',
    'approvedAmount',
    'submittedAt',
  ];

  protected onPage(event: PageEvent): void {
    this.pageChange.emit({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }
}
