import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { ListTablesQueryDto } from '../../../../api-services/tables/tables-api.model';
import { TablesApiService } from '../../../../api-services/tables/tables-api.service';

@Component({
  selector: 'app-table-qr-code',
  standalone: false,
  templateUrl: './table-qr-code.component.html',
})
export class TableQrCodeComponent implements OnInit {
  readonly table: ListTablesQueryDto = inject(MAT_DIALOG_DATA);
  readonly imageUrl = signal<string | null>(null);
  readonly loadFailed = signal(false);

  private readonly api = inject(TablesApiService);
  private readonly destroyRef = inject(DestroyRef);

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => {
      const url = this.imageUrl();
      if (url) {
        URL.revokeObjectURL(url);
      }
    });

    this.api.getQrCode(this.table.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (image) => this.imageUrl.set(URL.createObjectURL(image)),
        error: () => this.loadFailed.set(true),
      });
  }
}