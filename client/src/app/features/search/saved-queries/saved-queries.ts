import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { LookupsDto, SavedQueryDto } from '../../../core/models';
import { filterLabels } from '../../../core/utils/filter-labels';

interface SavedQueryView {
  query: SavedQueryDto;
  summary: string;
}

@Component({
  selector: 'app-saved-queries',
  imports: [MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule],
  templateUrl: './saved-queries.html',
  styleUrl: './saved-queries.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SavedQueries {
  readonly queries = input.required<SavedQueryDto[]>();
  readonly lookups = input<LookupsDto | null>(null);
  readonly loading = input(false);
  readonly disabled = input(false);

  readonly run = output<SavedQueryDto>();
  readonly remove = output<SavedQueryDto>();

  protected readonly views = computed<SavedQueryView[]>(() => {
    const lookups = this.lookups();
    return this.queries().map((query) => {
      const labels = filterLabels(query.filters, lookups);
      return { query, summary: labels.length > 0 ? labels.join(' · ') : 'כל הבקשות' };
    });
  });
}
