import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SupportRequestsApi } from './support-requests-api';

describe('SupportRequestsApi', () => {
  let api: SupportRequestsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(SupportRequestsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('omits null filters from the query string', () => {
    api
      .search({ applicantType: null, field: 'Sport', status: null, year: 2025 }, 2, 50)
      .subscribe();

    const req = http.expectOne((r) => r.url === '/api/support-requests');
    expect(req.request.params.keys().sort()).toEqual(['field', 'page', 'pageSize', 'year']);
    expect(req.request.params.get('field')).toBe('Sport');
    expect(req.request.params.get('year')).toBe('2025');
    expect(req.request.params.get('page')).toBe('2');
    req.flush({ items: [], page: 2, pageSize: 50, totalCount: 0 });
  });
});
