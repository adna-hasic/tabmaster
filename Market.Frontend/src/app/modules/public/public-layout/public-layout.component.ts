import { Component, inject } from '@angular/core';
import { TableSessionService } from '../../../core/services/table-session/table-session-service';

/**
 * Layout javnog dijela: zaglavlje + stranica (router-outlet) + podnožje.
 * Nove javne stranice dodaj kao children u public-routing-module.ts.
 */
@Component({
  selector: 'app-public-layout',
  standalone: false,
  templateUrl: './public-layout.component.html',
  styleUrl: './public-layout.component.scss',
})
export class PublicLayoutComponent {
  readonly tableSession = inject(TableSessionService);
  currentYear = new Date().getFullYear();
}
