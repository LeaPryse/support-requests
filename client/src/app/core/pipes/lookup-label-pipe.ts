import { Pipe, PipeTransform } from '@angular/core';
import { LookupOption } from '../models';
import { labelOf } from '../utils/filter-labels';

/** `{{ row.status | lookupLabel: lookups()?.statuses }}` -> Hebrew label from /api/lookups. */
@Pipe({ name: 'lookupLabel' })
export class LookupLabelPipe implements PipeTransform {
  transform<T extends string>(
    value: T | null,
    options: readonly LookupOption<T>[] | null | undefined,
  ): string {
    return labelOf(value, options);
  }
}
