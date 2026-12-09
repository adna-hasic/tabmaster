import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CatalogApiService } from '../../../api-services/catalog/catalog-api.service';
import { GetMenuQueryDto } from '../../../api-services/catalog/catalog-api.model';
import { TableSessionService } from '../../../core/services/table-session/table-session-service';
import { orderMenu } from './menu-order';

@Component({
  selector: 'app-menu',
  standalone: false,
  templateUrl: './menu.component.html',
  styleUrl: './menu.component.scss',
})
export class MenuComponent implements OnInit {
  private readonly catalogApi = inject(CatalogApiService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly failedImages = signal<ReadonlySet<number>>(new Set());

  readonly table = inject(TableSessionService).table;
  readonly menu = signal<GetMenuQueryDto | null>(null);
  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly selectedCategoryId = signal<number | null>(null);
  readonly searchTerm = signal('');

  readonly filteredProducts = computed(() => {
    const products = this.menu()?.products ?? [];
    const categoryId = this.selectedCategoryId();
    const searchTerm = this.searchTerm().trim().toLocaleLowerCase('bs-BA');

    return products.filter((product) =>
      (categoryId === null || product.categoryId === categoryId) &&
      product.name.toLocaleLowerCase('bs-BA').includes(searchTerm)
    );
  });

  imageFailed(productId: number): boolean {
    return this.failedImages().has(productId);
  }

  markImageFailed(productId: number): void {
    this.failedImages.update((ids) => new Set([...ids, productId]));
  }

  clearSearch(): void {
    this.searchTerm.set('');
  }

  ngOnInit(): void {
    this.catalogApi.getMenu()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (menu) => {
          this.menu.set(orderMenu(menu));
          this.loading.set(false);
        },
        error: () => {
          this.loadFailed.set(true);
          this.loading.set(false);
        },
      });
  }
}