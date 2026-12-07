import { Injectable, signal } from '@angular/core';

interface TableSession {
  token: string;
  tableNumber: number;
}

@Injectable({ providedIn: 'root' })
export class TableSessionService {
  private readonly storageKey = 'tabmaster.table-session';
  private readonly current = signal<TableSession | null>(this.readSession());

  readonly table = this.current.asReadonly();

  setTable(token: string, tableNumber: number): void {
    const table = { token, tableNumber };
    sessionStorage.setItem(this.storageKey, JSON.stringify(table));
    this.current.set(table);
  }

  clear(): void {
    sessionStorage.removeItem(this.storageKey);
    this.current.set(null);
  }

  private readSession(): TableSession | null {
    try {
      const stored = sessionStorage.getItem(this.storageKey);
      return stored ? JSON.parse(stored) as TableSession : null;
    } catch {
      return null;
    }
  }
}