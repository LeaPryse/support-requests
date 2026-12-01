import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable } from 'rxjs';
import { SavedQueryDto } from '../../../core/models';

export interface SaveQueryDialogData {
  /** Short Hebrew summary of the filters being saved. */
  summary: string;
  freeText: string | null;
  /** Performs the save; the dialog stays open (and usable) if it errors. */
  save: (name: string) => Observable<SavedQueryDto>;
}

const NAME_MAX_LENGTH = 100;

function notBlank(control: AbstractControl<string>): ValidationErrors | null {
  return (control.value ?? '').trim().length === 0 ? { required: true } : null;
}

@Component({
  selector: 'app-save-query-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>שמירת שאילתה</h2>
    <form [formGroup]="form" (ngSubmit)="onSave()">
      <mat-dialog-content>
        <p class="summary">{{ data.summary }}</p>
        @if (data.freeText) {
          <p class="free-text">"{{ data.freeText }}"</p>
        }
        <mat-form-field appearance="outline" class="name-field">
          <mat-label>שם השאילתה</mat-label>
          <input matInput [formControl]="name" [maxlength]="maxLength" cdkFocusInitial autocomplete="off" />
          <mat-hint align="end">{{ name.value.length }}/{{ maxLength }}</mat-hint>
          @if (name.hasError('required')) {
            <mat-error>נא להזין שם</mat-error>
          } @else if (name.hasError('maxlength')) {
            <mat-error>עד {{ maxLength }} תווים</mat-error>
          } @else if (name.hasError('duplicate')) {
            <mat-error>כבר קיימת שאילתה בשם זה</mat-error>
          }
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close [disabled]="saving()">ביטול</button>
        <button mat-flat-button type="submit" [disabled]="saving()">שמור</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .name-field { width: 100%; }
    .summary { margin-top: 0; }
    .free-text { font-style: italic; color: var(--mat-sys-on-surface-variant); }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SaveQueryDialog {
  protected readonly data = inject<SaveQueryDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<SaveQueryDialog, SavedQueryDto>>(MatDialogRef);

  protected readonly maxLength = NAME_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly name = new FormControl('', {
    nonNullable: true,
    validators: [notBlank, Validators.maxLength(NAME_MAX_LENGTH)],
  });
  /** Wrapping group so the <form> gets FormGroupDirective (ngSubmit + no native submit). */
  protected readonly form = new FormGroup({ name: this.name });

  protected onSave(): void {
    if (this.saving()) return;
    this.name.markAsTouched();
    const trimmed = this.name.value.trim();
    if (this.name.invalid || trimmed.length > NAME_MAX_LENGTH) return;

    this.saving.set(true);
    this.dialogRef.disableClose = true;
    this.data.save(trimmed).subscribe({
      next: (created) => this.dialogRef.close(created),
      error: (error: unknown) => {
        // The error interceptor already shows the server message in a snackbar.
        this.saving.set(false);
        this.dialogRef.disableClose = false;
        if (error instanceof HttpErrorResponse && error.status === 409) {
          this.name.setErrors({ duplicate: true });
        }
      },
    });
  }
}
