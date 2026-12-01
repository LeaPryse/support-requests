import { ChangeDetectionStrategy, Component, effect, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import {
  ApplicantType,
  EMPTY_FILTERS,
  LookupsDto,
  RequestStatus,
  SearchFilters,
  SupportField,
} from '../../../core/models';

type FilterFormGroup = FormGroup<{
  applicantType: FormControl<ApplicantType | null>;
  field: FormControl<SupportField | null>;
  status: FormControl<RequestStatus | null>;
  year: FormControl<number | null>;
}>;

@Component({
  selector: 'app-filter-form',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatSelectModule, MatButtonModule],
  templateUrl: './filter-form.html',
  styleUrl: './filter-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilterForm {
  readonly lookups = input<LookupsDto | null>(null);
  /** Values pushed by the container (natural search, saved query, clear). */
  readonly filters = input.required<SearchFilters>();
  readonly loading = input(false);

  /** Emitted only for manual edits by the user. */
  readonly filtersEdited = output<SearchFilters>();
  readonly searchRequested = output<SearchFilters>();
  readonly cleared = output<void>();

  protected readonly form: FilterFormGroup = new FormGroup({
    applicantType: new FormControl<ApplicantType | null>(null),
    field: new FormControl<SupportField | null>(null),
    status: new FormControl<RequestStatus | null>(null),
    year: new FormControl<number | null>(null),
  });

  constructor() {
    // Programmatic updates do not emit valueChanges, so they are not treated as manual edits.
    effect(() => {
      this.form.setValue({ ...this.filters() }, { emitEvent: false });
    });

    this.form.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.filtersEdited.emit(this.form.getRawValue()));
  }

  protected onSubmit(): void {
    this.searchRequested.emit(this.form.getRawValue());
  }

  protected onClear(): void {
    this.form.setValue({ ...EMPTY_FILTERS });
    this.cleared.emit();
  }
}
