import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FreeTextQuery } from './free-text-query';

describe('FreeTextQuery provider badge', () => {
  let fixture: ComponentFixture<FreeTextQuery>;

  const badge = (): HTMLElement | null =>
    (fixture.nativeElement as HTMLElement).querySelector('[data-testid="provider-badge"]');

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FreeTextQuery],
    }).compileComponents();
    fixture = TestBed.createComponent(FreeTextQuery);
  });

  it('shows the AI badge for llm', () => {
    fixture.componentRef.setInput('state', 'recognized');
    fixture.componentRef.setInput('recognizedLabels', ['ספורט']);
    fixture.componentRef.setInput('provider', 'llm');
    fixture.detectChanges();
    expect(badge()?.textContent).toContain('נותח באמצעות AI');
    expect(badge()?.textContent).toContain('auto_awesome');
  });

  it('shows the keyword badge for keyword', () => {
    fixture.componentRef.setInput('state', 'recognized');
    fixture.componentRef.setInput('provider', 'keyword');
    fixture.detectChanges();
    expect(badge()?.textContent).toContain('זוהה לפי מילות מפתח');
    expect(badge()?.textContent).toContain('manage_search');
  });

  it('hides the badge when unrecognized or idle', () => {
    fixture.componentRef.setInput('state', 'unrecognized');
    fixture.componentRef.setInput('provider', 'llm');
    fixture.detectChanges();
    expect(badge()).toBeNull();

    fixture.componentRef.setInput('state', 'idle');
    fixture.detectChanges();
    expect(badge()).toBeNull();
  });

  it('hides the badge when provider is null', () => {
    fixture.componentRef.setInput('state', 'recognized');
    fixture.detectChanges();
    expect(badge()).toBeNull();
  });

  it('shows a spinner and disables the button while loading', () => {
    fixture.componentRef.setInput('loading', true);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('mat-progress-spinner')).not.toBeNull();
    expect(el.querySelector<HTMLButtonElement>('button.ask')?.disabled).toBeTrue();
  });
});
