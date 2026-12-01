import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatToolbarModule } from '@angular/material/toolbar';
import { SearchPage } from './features/search/search-page/search-page';

@Component({
  selector: 'app-root',
  imports: [MatToolbarModule, SearchPage],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {}
