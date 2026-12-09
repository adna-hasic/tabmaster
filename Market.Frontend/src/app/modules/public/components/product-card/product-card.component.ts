import { Component, DestroyRef, inject, Input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { CartService } from '../../../../core/services/cart/cart.service';
import { ToasterService } from '../../../../core/services/toaster.service';

/**
 * Podaci za karticu proizvoda – odgovaraju i proizvodu sa /Catalog/home i sa /Products.
 */
export interface ProductCardItem {
  id: number;
  name: string;
  description?: string | null;
  /** cijena u KM */
  price: number;
  categoryName: string;
  imageUrl: string | null;
  isAvailable: boolean;
  stockQuantity: number;
}

/**
 * Kartica proizvoda (početna stranica, pretraga): slika, naziv, cijena u odabranoj valuti,
 * dodavanje u korpu.
 */
@Component({
  selector: 'app-product-card',
  standalone: false,
  templateUrl: './product-card.component.html',
  styleUrl: './product-card.component.scss'
})
export class ProductCardComponent {
  @Input({ required: true }) product!: ProductCardItem;

  private readonly destroyRef = inject(DestroyRef);
  private readonly cart = inject(CartService);
  private toaster = inject(ToasterService);
  private translate = inject(TranslateService);

  get outOfStock(): boolean {
    return this.product.stockQuantity <= 0;
  }

  addToCart(): void {
    const product = this.product;
    this.cart.add(product).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: added => {
        if (added) {
          this.toaster.success(this.translate.instant('CART.ADDED', { name: product.name }), 2000);
        } else {
          this.toaster.error(this.translate.instant('CART.ADD_UNAVAILABLE'));
        }
      },
      error: () => this.toaster.error(this.translate.instant('CART.ADD_FAILED'))
    });
  }
}
