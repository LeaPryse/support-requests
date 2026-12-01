import { HttpErrorResponse } from '@angular/common/http';
import { toMessage } from './error-interceptor';

describe('toMessage', () => {
  it('prefers detail', () => {
    const error = new HttpErrorResponse({
      status: 409,
      error: { title: 'Conflict', detail: 'A saved query named x already exists.' },
    });
    expect(toMessage(error)).toBe('A saved query named x already exists.');
  });

  it('falls back to the first validation message', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { title: 'One or more validation errors occurred.', errors: { status: ['bad status'] } },
    });
    expect(toMessage(error)).toBe('bad status');
  });

  it('falls back to title', () => {
    const error = new HttpErrorResponse({ status: 404, error: { title: 'Not Found' } });
    expect(toMessage(error)).toBe('Not Found');
  });

  it('reports network errors in Hebrew', () => {
    const error = new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') });
    expect(toMessage(error)).toBe('לא ניתן להתחבר לשרת');
  });
});
