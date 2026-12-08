import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, EMPTY, map, switchMap } from 'rxjs';
import { TablesApiService } from '../../../api-services/tables/tables-api.service';
import { TableSessionService } from '../../../core/services/table-session/table-session-service';

@Component({
  selector: 'app-table-entry',
  standalone: false,
  template: `
    @if (failed()) {
      <p role="alert">Pristup stolu nije potvrđen. Provjeri QR kod i pokušaj ponovo.</p>
    } @else {
      <p role="status">Provjeravamo QR kod stola…</p>
    }
  `,
})
export class TableEntryComponent implements OnInit {
  readonly failed = signal(false);

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly tablesApi = inject(TablesApiService);
  private readonly tableSession = inject(TableSessionService);
  private readonly destroyRef = inject(DestroyRef);

  ngOnInit(): void {
    this.route.paramMap.pipe(
      switchMap((params) => {
        const token = params.get('token') ?? '';

        this.failed.set(false);
        this.tableSession.clear();

        return this.tablesApi.getByToken(token).pipe(
          map(({ tableNumber }) => ({ token, tableNumber })),
          catchError(() => {
            this.failed.set(true);
            return EMPTY;
          })
        );
      }),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(({ token, tableNumber }) => {
      this.tableSession.setTable(token, tableNumber);
      void this.router.navigateByUrl('/menu', { replaceUrl: true });
    });
  }
}