// products.component.ts

import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { TranslateService } from '@ngx-translate/core';
import {
  ListProductsRequest,
  ListProductsQueryDto
} from '../../../../api-services/products/products-api.models';
import { ProductsApiService } from '../../../../api-services/products/products-api.service';
import { BaseListPagedComponent } from '../../../../core/components/base-classes/base-list-paged-component';
import { ToasterService } from '../../../../core/services/toaster.service';
import { DialogHelperService } from '../../../shared/services/dialog-helper.service';
import { DialogButton } from '../../../shared/models/dialog-config.model';
import { SharedModule } from '../../../shared/shared-module';
import { CurrentUserService } from '../../../../core/services/auth/current-user.service';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './products.component.html',
  styleUrl: './products.component.scss'
})
export class ProductsComponent
  extends BaseListPagedComponent<ListProductsQueryDto, ListProductsRequest>
  implements OnInit {

  private api = inject(ProductsApiService);
  private router = inject(Router);
  private toaster = inject(ToasterService);
  private dialogHelper = inject(DialogHelperService);
  private translate = inject(TranslateService);

  private readonly destroyRef = inject(DestroyRef);
  protected readonly isAdmin = inject(CurrentUserService).isAdmin;
  protected readonly savingAvailability = signal<ReadonlySet<number>>(new Set());

  displayedColumns: string[] = [
    'image',
    'name',
    'categoryName',
    'price',
    'stockQuantity',
    'isEnabled',
    'isAvailable',
    'actions'
  ];

  constructor() {
    super();
    this.request = new ListProductsRequest();
  }

  ngOnInit(): void {
    this.initList();
  }

  protected loadPagedData(): void {
    this.startLoading();

    this.api.list(this.request).subscribe({
      next: (response) => {
        this.handlePageResult(response);
        this.stopLoading();
      },
      error: (err) => {
        this.stopLoading(this.translate.instant('PRODUCTS.DIALOGS.ERROR_LOAD_LIST'));
        console.error('Load products error:', err);
      }
    });
  }

  // === UI Actions ===

  changeAvailability(product: ListProductsQueryDto): void {
    if (this.savingAvailability().has(product.id)) return;

    const isAvailable = !product.isAvailable;
    this.savingAvailability.update(ids => new Set([...ids, product.id]));
    this.api.changeAvailability(product.id, isAvailable)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.savingAvailability.update(
          ids => new Set([...ids].filter(id => id !== product.id))
        ))
      )
      .subscribe({
        next: () => {
          this.items = this.items.map(item =>
            item.id === product.id ? { ...item, isAvailable } : item
          );
        },
        error: err => {
          if (err.status !== 403) {
            this.toaster.error(this.translate.instant('PRODUCTS.AVAILABILITY.SAVE_ERROR'));
          }
        }
      });
  }

  onCreate(): void {
    this.router.navigate(['/admin/products/add']);
  }

  onEdit(product: ListProductsQueryDto): void {
    this.router.navigate(['/admin/products', product.id, 'edit']);
  }

  onDelete(product: ListProductsQueryDto): void {
    this.dialogHelper.product.confirmDelete(product.name).subscribe(result => {
      if (result && result.button === DialogButton.DELETE) {
        this.performDelete(product);
      }
    });
  }

  private performDelete(product: ListProductsQueryDto): void {
    this.startLoading();

    this.api.delete(product.id).subscribe({
      next: () => {
        this.dialogHelper.product.showDeleteSuccess().subscribe();
        this.loadPagedData();
      },
      error: (err) => {
        this.stopLoading();

        this.dialogHelper.showError(
          'DIALOGS.TITLES.ERROR',
          'PRODUCTS.DIALOGS.ERROR_DELETE'
        ).subscribe();

        console.error('Delete product error:', err);
      }
    });
  }

  onSearch(): void {
    this.request.paging.page = 1;
    this.loadPagedData();
  }
}
