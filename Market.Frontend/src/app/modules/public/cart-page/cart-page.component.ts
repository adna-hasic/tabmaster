import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TableSessionService } from '../../../core/services/table-session/table-session-service';
import { CartService } from '../../../core/services/cart/cart.service';
import { CurrencyService } from '../../../core/services/currency/currency.service';

@Component({
  selector: 'app-cart-page',
  standalone: false,
  templateUrl: './cart-page.component.html',
  styleUrl: './cart-page.component.scss'
})
export class CartPageComponent {
  protected cart = inject(CartService);
  protected currency = inject(CurrencyService);
  private readonly table = inject(TableSessionService).table;
  private readonly queryParams = toSignal(inject(ActivatedRoute).queryParamMap);
  protected readonly tableOrder = computed(() =>
    this.queryParams()?.get('table') === 'true' && this.table() !== null
  );
}
