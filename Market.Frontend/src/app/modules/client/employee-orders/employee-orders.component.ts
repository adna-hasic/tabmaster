import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialog } from '@angular/material/dialog';
import { BehaviorSubject, EMPTY, Subject, catchError, exhaustMap, merge, switchMap, timer } from 'rxjs';
import { ListTableOrdersRequest, OrderStatusType, PaymentMethodType, TableOrder } from '../../../api-services/orders/orders-api.models';
import { OrdersApiService } from '../../../api-services/orders/orders-api.service';
import { OrderStatusHelper } from '../../../api-services/orders/order-status.helper';
import { SharedModule } from '../../shared/shared-module';

function statusLabel(status: OrderStatusType): string {
  return status === OrderStatusType.Draft ? 'EMPLOYEE_ORDERS.RECEIVED' : OrderStatusHelper.getLabel(status);
}

function paymentIcon(method: PaymentMethodType | null): string {
  return method === PaymentMethodType.Cash ? 'payments' : method === PaymentMethodType.Card ? 'credit_card' : 'account_balance_wallet';
}

function paymentLabel(method: PaymentMethodType | null): string {
  switch (method) {
    case PaymentMethodType.Cash: return 'ORDERS.PAYMENT_METHOD.CASH';
    case PaymentMethodType.Card: return 'ORDERS.PAYMENT_METHOD.CARD';
    default: return 'ORDERS.PAYMENT_METHOD.UNKNOWN';
  }
}

@Component({
  selector: 'app-table-order-details',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './table-order-details.component.html',
  styleUrl: './employee-orders.component.scss'
})
export class TableOrderDetailsComponent {
  readonly order = inject<TableOrder>(MAT_DIALOG_DATA);
  readonly statusHelper = OrderStatusHelper;
  readonly paymentLabel = paymentLabel;
  readonly paymentIcon = paymentIcon;
  readonly statusLabel = statusLabel;
}

@Component({
  selector: 'app-employee-orders',
  standalone: true,
  imports: [SharedModule],
  templateUrl: './employee-orders.component.html',
  styleUrl: './employee-orders.component.scss'
})
export class EmployeeOrdersComponent implements OnInit {
  private readonly api = inject(OrdersApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly dialog = inject(MatDialog);
  private readonly refresh = new Subject<void>();
  private readonly requestChanges = new BehaviorSubject<ListTableOrdersRequest>(new ListTableOrdersRequest());

  protected readonly statusHelper = OrderStatusHelper;
  protected readonly paymentLabel = paymentLabel;
  readonly paymentIcon = paymentIcon;
  readonly statusLabel = statusLabel;
  protected readonly statuses = [OrderStatusType.Draft, OrderStatusType.Confirmed, OrderStatusType.Paid];
  protected orders: TableOrder[] = [];
  protected status: OrderStatusType | null = null;
  protected page = 1;
  protected totalPages = 0;
  protected lastRefresh: Date | null = null;
  protected refreshFailed = false;
  protected loading = true;

  ngOnInit(): void {
    // Changing filters cancels obsolete requests; polling never overlaps within one view.
    this.requestChanges.pipe(
      switchMap(request => merge(timer(0, 5000), this.refresh).pipe(
        exhaustMap(() => this.api.listTableOrders(request).pipe(
          catchError(() => {
            this.loading = false;
            this.refreshFailed = true;
            return EMPTY;
          })
        ))
      )),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(response => {
      this.orders = response.items;
      this.totalPages = response.totalPages;
      this.lastRefresh = new Date();
      this.refreshFailed = false;
      this.loading = false;
      if (this.page > Math.max(1, response.totalPages)) this.changePage(Math.max(1, response.totalPages));
    });
  }

  protected changeStatus(status: OrderStatusType | null): void {
    this.status = status;
    this.changePage(1);
  }

  protected changePage(page: number): void {
    this.page = page;
    const request = new ListTableOrdersRequest();
    request.status = this.status;
    request.paging.page = page;
    request.paging.pageSize = 20;
    this.requestChanges.next(request);
  }

  protected refreshNow(): void {
    this.refresh.next();
  }

  protected viewDetails(order: TableOrder): void {
    this.dialog.open(TableOrderDetailsComponent, { data: order, width: '640px', maxWidth: '95vw' });
  }
}
