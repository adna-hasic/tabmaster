import { computed, inject, Injectable, signal } from '@angular/core';
import { CART_ITEM_NOTE_MAX_LENGTH, CART_MAX_QUANTITY, CartItem, CartProduct } from './cart.models';
import { catchError, forkJoin, map, Observable, of, throwError } from 'rxjs';
import { ProductsApiService } from '../../../api-services/products/products-api.service';

/**
 * Korpa kupca: stanje u signalu, kopija u localStorage (ostaje nakon refresha).
 *
 * Komponente čitaju signale (items(), itemCount(), total()) i mijenjaju korpu samo kroz
 * metode ovog servisa. Stanje se nikad ne mijenja "u mjestu" – uvijek se postavlja novi niz,
 * pa signal javi promjenu svima koji ga čitaju (badge u headeru, stranica korpe, checkout).
 */
@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly STORAGE_KEY = 'market_cart_v1';
  private readonly productsApi = inject(ProductsApiService);

  private readonly _items = signal<CartItem[]>(this.readStorage());

  /** stavke korpe (readonly) */
  readonly items = this._items.asReadonly();

  /** broj različitih proizvoda (badge u headeru) */
  readonly itemCount = computed(() => this._items().length);

  /** ukupna količina svih stavki */
  readonly totalQuantity = computed(() =>
    this._items().reduce((sum, item) => sum + item.quantity, 0)
  );

  /** ukupno u KM po cijenama iz korpe (informativno – konačni iznos računa server) */
  readonly total = computed(() =>
    this._items().reduce((sum, item) => sum + item.price * item.quantity, 0)
  );

  readonly isEmpty = computed(() => this._items().length === 0);

  /** Dodaje proizvod; ako je već u korpi, povećava količinu. */
  add(product: CartProduct, quantity = 1): Observable<boolean> {
    if (!product.isAvailable || product.stockQuantity <= 0) return of(false);

    // Catalog pages can stay open while staff change availability.
    return this.productsApi.getById(product.id).pipe(
      map(current => {
        if (!current.isAvailable || current.stockQuantity <= 0) return false;
        this.addAvailableProduct(current, quantity);
        return true;
      }),
      catchError(error => error.status === 404 ? of(false) : throwError(() => error))
    );
  }

  private addAvailableProduct(product: CartProduct, quantity: number): void {
    const existing = this._items().find((i) => i.productId === product.id);

    if (existing) {
      this.setQuantity(product.id, existing.quantity + quantity);
      return;
    }

    this.update([
      ...this._items(),
      {
        productId: product.id,
        name: product.name,
        price: product.price,
        quantity: clampQuantity(quantity),
        note: '',
        imageUrl: product.imageUrl ?? null
      }
    ]);
  }

  /** Postavlja tačnu količinu (1..999). */
  setQuantity(productId: number, quantity: number): void {
    this.update(
      this._items().map((item) =>
        item.productId === productId ? { ...item, quantity: clampQuantity(quantity) } : item
      )
    );
  }

  setNote(productId: number, note: string): void {
    this.update(
      this._items().map((item) =>
        item.productId === productId ? { ...item, note: note.slice(0, CART_ITEM_NOTE_MAX_LENGTH) } : item
      )
    );
  }

  remove(productId: number): void {
    this.update(this._items().filter((item) => item.productId !== productId));
  }

  refreshPrices(): Observable<void> {
    const items = this._items();
    if (!items.length) return of(undefined);

    return forkJoin(items.map(item => this.productsApi.getById(item.productId))).pipe(
      map(products => {
        const prices = new Map(products.map(product => [product.id, product.price]));
        this.update(this._items().map(item => ({
          ...item,
          price: prices.get(item.productId) ?? item.price
        })));
      })
    );
  }

  clear(): void {
    this.update([]);
  }

  private update(items: CartItem[]): void {
    this._items.set(items);
    try {
      localStorage.setItem(this.STORAGE_KEY, JSON.stringify(items));
    } catch {
      // localStorage nije dostupan ili je pun → korpa radi do refresha stranice
    }
  }

  /**
   * localStorage može sadržavati bilo šta (stara verzija aplikacije, ručna izmjena),
   * pa zadržavamo samo ispravne stavke.
   */
  private readStorage(): CartItem[] {
    try {
      const parsed: unknown = JSON.parse(localStorage.getItem(this.STORAGE_KEY) ?? '[]');
      if (!Array.isArray(parsed)) {
        return [];
      }
      return parsed
        .filter(
          (i): i is CartItem =>
            !!i &&
            Number.isInteger(i.productId) &&
            typeof i.name === 'string' &&
            typeof i.price === 'number' &&
            Number.isInteger(i.quantity)
        )
        .map((i) => ({
          ...i,
          quantity: clampQuantity(i.quantity),
          imageUrl: i.imageUrl ?? null,
          note: typeof i.note === 'string' ? i.note.slice(0, CART_ITEM_NOTE_MAX_LENGTH) : ''
        }));
    } catch {
      return [];
    }
  }
}

function clampQuantity(quantity: number): number {
  const whole = Math.trunc(Number(quantity));
  return Number.isFinite(whole) ? Math.min(Math.max(whole, 1), CART_MAX_QUANTITY) : 1;
}
