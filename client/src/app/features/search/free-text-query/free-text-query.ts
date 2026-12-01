import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { NaturalSearchProvider } from '../../../core/models/natural-search';

/** Mirrors the server rule: after trim 2..500 chars. */
function trimmedLength(min: number, max: number) {
  return (control: AbstractControl<string>): ValidationErrors | null => {
    const length = (control.value ?? '').trim().length;
    if (length === 0) return { required: true };
    if (length < min) return { minlength: { requiredLength: min, actualLength: length } };
    if (length > max) return { maxlength: { requiredLength: max, actualLength: length } };
    return null;
  };
}

export type FreeTextState = 'idle' | 'recognized' | 'unrecognized';

@Component({
  selector: 'app-free-text-query',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatChipsModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatTooltipModule,
  ],
  templateUrl: './free-text-query.html',
  styleUrl: './free-text-query.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FreeTextQuery {
  readonly loading = input(false);
  readonly state = input<FreeTextState>('idle');
  /** Hebrew labels of the recognized filters (shown as chips). */
  readonly recognizedLabels = input<string[]>([]);

  /** Which parser understood the question; shown as a badge next to the chips. */
  readonly provider = input<NaturalSearchProvider | null>(null);

  readonly asked = output<string>();

  protected readonly maxLength = 500;
  protected readonly text = new FormControl('', {
    nonNullable: true,
    validators: [trimmedLength(2, this.maxLength), Validators.maxLength(this.maxLength)],
  });
  /** Wrapping group so the <form> gets FormGroupDirective (ngSubmit + no native submit). */
  protected readonly form = new FormGroup({ text: this.text });

  protected onSubmit(): void {
    if (this.text.invalid) {
      this.text.markAsTouched();
      return;
    }
    this.asked.emit(this.text.value.trim());
  }
}
