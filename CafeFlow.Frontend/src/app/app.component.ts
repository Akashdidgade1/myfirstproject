import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../environments/environment';
import { NotificationService } from './services/notification.service';

interface Table { id: string; tableNumber: number; capacity: number; status: string; }
interface MenuItem { id: string; name: string; description?: string; price: number; isAvailable: boolean; }
interface Category { id: string; name: string; items: MenuItem[]; }
interface CartItem { item: MenuItem; quantity: number; }
interface Waiter { id: string; name: string; role: string; }
interface Invoice { invoiceId: string; invoiceNumber: string; subtotal: number; taxTotal: number; discountTotal: number; total: number; }
interface KitchenTicket { ticketId: string; stationId: string; receivedAt: string; items: { itemId: string; menuItemId: string; quantity: number; specialInstructions?: string; status: string }[]; }

@Component({
  selector: 'cf-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit {
  private http = inject(HttpClient);
  private notifications = inject(NotificationService);
  apiUrl = `${environment.apiUrl}/api`;
  email = 'owner@cafeflow.local';
  password = 'CafeFlow123!';
  token = localStorage.getItem('cafeflow_token') ?? '';
  user: any = null;
  restaurantId = '';
  tables: Table[] = [];
  categories: Category[] = [];
  waiters: Waiter[] = [];
  selectedWaiterId = '';
  selectedTable: Table | null = null;
  sessionId = '';
  cart: CartItem[] = [];
  orderId = '';
  invoice: Invoice | null = null;
  kitchenTickets: KitchenTicket[] = [];
  message = '';

  ngOnInit() {
    if (this.token) {
      this.restoreUser();
      this.loadRestaurant();
      this.loadKitchenTickets();
      this.connectNotifications();
    }
  }

  private connectNotifications() {
    this.notifications.connect(this.token).then(() => {
      this.notifications.on('TableStatusChanged', () => this.loadTables());
      this.notifications.on('OrderCreated', () => this.loadKitchenTickets());
      this.notifications.on('ItemReady', () => this.loadKitchenTickets());
    }).catch(() => this.message = 'Live notifications unavailable');
  }

  restoreUser() {
    try {
      const payload = this.token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const claims = JSON.parse(decodeURIComponent(atob(payload).split('').map(c =>
        '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2)).join('')));
      const nameKey = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name';
      const roleKey = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
      this.user = {
        name: claims.name ?? claims[nameKey] ?? 'CafeFlow user',
        role: claims.role ?? claims[roleKey] ?? 'Staff'
      };
    } catch {
      this.user = null;
    }
  }

  login() {
    this.http.post<any>(`${this.apiUrl}/auth/login`, { email: this.email, password: this.password })
      .subscribe({
        next: result => {
          this.token = result.token;
          this.user = result.user;
          localStorage.setItem('cafeflow_token', this.token);
          this.loadRestaurant();
          this.loadKitchenTickets();
          this.connectNotifications();
        },
        error: () => this.message = 'Login failed'
      });
  }

  loadTables() {
    this.http.get<Table[]>(`${this.apiUrl}/restaurants/${this.restaurantId}/tables`).subscribe({
      next: tables => this.tables = tables,
      error: () => this.message = 'Unable to load tables'
    });
  }

  loadRestaurant() {
    this.http.get<any[]>(`${this.apiUrl}/restaurants`).subscribe({
      next: restaurants => {
        if (!restaurants.length) return;
        this.restaurantId = restaurants[0].id;
        this.loadTables();
        this.loadMenu();
        this.loadWaiters();
      }
    });
  }

  loadMenu() {
    this.http.get<{ categories: Category[] }>(`${this.apiUrl}/restaurants/${this.restaurantId}/menu`).subscribe({
      next: result => this.categories = result.categories
    });
  }

  loadWaiters() {
    this.http.get<Waiter[]>(`${this.apiUrl}/restaurants/${this.restaurantId}/waiters`).subscribe({
      next: waiters => {
        this.waiters = waiters;
        this.selectedWaiterId = waiters.find(w => w.role === 'Waiter')?.id ?? waiters[0]?.id ?? '';
      }
    });
  }

  selectTable(table: Table) {
    this.selectedTable = table;
  }

  createSession() {
    if (!this.selectedTable || !this.selectedWaiterId) return;
    this.http.post<any>(`${this.apiUrl}/sessions`, {
      tableId: this.selectedTable.id,
      waiterId: this.selectedWaiterId
    }).subscribe({
      next: session => {
        this.sessionId = session.id;
        this.message = `Session opened at table ${this.selectedTable?.tableNumber}`;
        this.loadTables();
      },
      error: error => this.message = error.error?.error?.message ?? 'Unable to open session'
    });
  }

  addToCart(item: MenuItem) {
    const existing = this.cart.find(entry => entry.item.id === item.id);
    if (existing) existing.quantity++;
    else this.cart.push({ item, quantity: 1 });
  }

  removeFromCart(item: MenuItem) {
    this.cart = this.cart.filter(entry => entry.item.id !== item.id);
  }

  cartTotal() {
    return this.cart.reduce((total, entry) => total + entry.item.price * entry.quantity, 0);
  }

  placeOrder() {
    if (!this.sessionId || !this.cart.length) return;
    this.http.post<any>(`${this.apiUrl}/orders`, {
      sessionId: this.sessionId,
      source: 'Waiter',
      items: this.cart.map(entry => ({
        menuItemId: entry.item.id,
        quantity: entry.quantity,
        specialInstructions: null
      })),
      specialInstructions: null
    }).subscribe({
      next: order => {
        this.orderId = order.id;
        this.message = `Order ${order.orderNumber} created`;
        this.cart = [];
      },
      error: error => this.message = error.error?.error?.message ?? 'Unable to create order'
    });
  }

  submitOrder() {
    if (!this.orderId) return;
    this.http.put<any>(`${this.apiUrl}/orders/${this.orderId}/submit`, {}).subscribe({
      next: () => this.message = 'Order submitted to the kitchen',
      error: error => this.message = error.error?.error?.message ?? 'Unable to submit order'
    });
  }

  generateInvoice() {
    if (!this.sessionId) return;
    this.http.post<Invoice>(`${this.apiUrl}/billing/invoice`, {
      sessionId: this.sessionId,
      discounts: []
    }).subscribe({
      next: invoice => {
        this.invoice = invoice;
        this.message = `Invoice ${invoice.invoiceNumber} generated`;
      },
      error: error => this.message = error.error?.error?.message ?? 'Unable to generate invoice'
    });
  }

  payInvoice() {
    if (!this.invoice) return;
    this.http.post<any>(`${this.apiUrl}/payments`, {
      invoiceId: this.invoice.invoiceId,
      method: 'Cash',
      amount: this.invoice.total,
      referenceNumber: null,
      cardLastFour: null,
      upiTransactionId: null
    }).subscribe({
      next: () => this.message = 'Payment completed',
      error: error => this.message = error.error?.error?.message ?? 'Unable to record payment'
    });
  }

  loadKitchenTickets() {
    this.http.get<KitchenTicket[]>(`${this.apiUrl}/kitchen/tickets`).subscribe({
      next: tickets => this.kitchenTickets = tickets,
      error: error => this.message = error.error?.error?.message ?? 'Unable to load kitchen tickets'
    });
  }

  markTicketReady(ticket: KitchenTicket) {
    this.http.put<any>(`${this.apiUrl}/kitchen/tickets/${ticket.ticketId}/ready`, {
      itemIds: ticket.items.map(item => item.itemId),
      markAllReady: true
    }).subscribe({
      next: () => {
        this.message = 'Kitchen ticket marked ready';
        this.loadKitchenTickets();
      },
      error: error => this.message = error.error?.error?.message ?? 'Unable to update kitchen ticket'
    });
  }

  closeSession() {
    if (!this.sessionId) return;
    this.http.put<any>(`${this.apiUrl}/sessions/${this.sessionId}/close`, {}).subscribe({
      next: () => {
        this.message = 'Session closed and table released';
        this.sessionId = '';
        this.orderId = '';
        this.invoice = null;
        this.loadTables();
      },
      error: error => this.message = error.error?.error?.message ?? 'Unable to close session'
    });
  }

  logout() {
    localStorage.removeItem('cafeflow_token');
    this.token = '';
    this.user = null;
    void this.notifications.disconnect();
  }
}
