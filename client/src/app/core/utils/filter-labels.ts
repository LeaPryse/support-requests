import { LookupOption, LookupsDto, SearchFilters } from '../models';

/** Hebrew label of an enum value from the lookups; falls back to the raw value. */
export function labelOf<T extends string>(
  value: T | null,
  options: readonly LookupOption<T>[] | null | undefined,
): string {
  if (value === null) {
    return '';
  }
  return options?.find((o) => o.value === value)?.label ?? value;
}

/** Labels of the non-null filters, in form order (applicant type, field, status, year). */
export function filterLabels(filters: SearchFilters, lookups: LookupsDto | null): string[] {
  const labels: string[] = [];
  if (filters.applicantType !== null) {
    labels.push(labelOf(filters.applicantType, lookups?.applicantTypes));
  }
  if (filters.field !== null) {
    labels.push(labelOf(filters.field, lookups?.fields));
  }
  if (filters.status !== null) {
    labels.push(labelOf(filters.status, lookups?.statuses));
  }
  if (filters.year !== null) {
    labels.push(String(filters.year));
  }
  return labels;
}

export function sameFilters(a: SearchFilters, b: SearchFilters): boolean {
  return (
    a.applicantType === b.applicantType &&
    a.field === b.field &&
    a.status === b.status &&
    a.year === b.year
  );
}
