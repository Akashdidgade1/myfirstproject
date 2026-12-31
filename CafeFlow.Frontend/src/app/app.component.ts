import { Component, inject, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { environment } from '../environments/environment';
import { NotificationService } from './services/notification.service';
import * as QRCode from 'qrcode';
import { Subscription, timer } from 'rxjs';

interface Table { id: string; tableNumber: number; capacity: number; status: string; }
interface MenuItem { id: string; name: string; description?: string; price: number; isAvailable: boolean; preparationTime?: number; }
interface Category { id: string; name: string; items: MenuItem[]; }
interface CartItem { item: MenuItem; quantity: number; }
interface Waiter { id: string; name: string; role: string; }
interface Invoice { invoiceId: string; invoiceNumber: string; subtotal: number; taxTotal: number; discountTotal: number; total: number; status?: string; }
interface BillingSession { id: string; tableNumber: number; status: string; invoice: Invoice | null; }
interface KitchenTicket { ticketId: string; stationId: string; receivedAt: string; items: { itemId: string; menuItemId: string; quantity: number; specialInstructions?: string; status: string }[]; }
interface AuthUser { id: string; name: string; role: string; restaurantId?: string; }
interface DailySales { date: string; totalSales: number; totalOrders: number; averageOrderValue: number; }
interface QrMenu { tableNumber: number; categories: Category[]; }
interface QrOrder {
  id: string;
  orderNumber: string;
  status: string;
  total: number;
  totalItems: number;
  readyItems: number;
}
interface QrSessionToken { token: string; tableNumber: number; expiresAt: string; }
interface QrSessionState { tableNumber: number; status: string; orders: QrOrder[]; }
interface OrderItemStatus { id: string; status: string; }
interface OrderDetails { id: string; status: string; items: OrderItemStatus[]; }

@Component({
  selector: 'cf-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent implements OnInit, OnDestroy {
  private http = inject(HttpClient);
  private notifications = inject(NotificationService);
  apiUrl = `${environment.apiUrl}/api`;
  email = '';
  password = '';
  token = localStorage.getItem('cafeflow_token') ?? '';
  user: AuthUser | null = null;
  restaurantId = '';
  tables: Table[] = [];
  categories: Category[] = [];
  waiters: Waiter[] = [];
  selectedWaiterId = '';
  selectedTable: Table | null = null;
  sessionId = '';
  cart: CartItem[] = [];
  orderId = '';
  orderStatus = '';
  orderItems: OrderItemStatus[] = [];
  invoice: Invoice | null = null;
  billingSessions: BillingSession[] = [];
  selectedBillingSessionId = '';
  kitchenTickets: KitchenTicket[] = [];
  dailySales: DailySales | null = null;
  message = '';
  isLoading = false;
  isSigningIn = false;
  itemSearch = '';
  editingMenuItem: MenuItem | null = null;
  menuForm = { name: '', description: '', price: 0, isAvailable: true, preparationTime: 0 };
  isSavingMenuItem = false;
  isQrMode = false;
  qrToken = '';
  qrTableNumber = 0;
  qrLink = '';
  qrCodeImage = '';
  qrExpiresAt = '';
  qrSessionStatus = '';
  qrOrders: QrOrder[] = [];
  qrBillRequested = false;
  isQrOrderSubmitting = false;
  private qrStatusPolling?: Subscription;

  ngOnInit() {
    const hash = window.location.hash.slice(1);
    this.qrToken = new URLSearchParams(hash).get('qr') ?? '';
    this.isQrMode = !!this.qrToken;
    if (this.isQrMode) {
      this.loadQrMenu();
      this.loadQrSession();
    }
    else if (this.token) this.restoreUser();
  }

  ngOnDestroy() {
    this.qrStatusPolling?.unsubscribe();
  }

  get canManageFloor() {
    return this.hasRole('Owner', 'Manager', 'Waiter');
  }

  get canUseKitchen() {
    return this.hasRole('Owner', 'Manager', 'Kitchen');
  }

  get canBill() {
    return this.hasRole('Owner', 'Manager', 'Waiter', 'Cashier');
  }

  get canManageMenu() {
    return this.hasRole('Owner', 'Manager');
  }

  get canTakePayment() {
    return this.hasRole('Owner', 'Manager', 'Cashier');
  }

  get filteredCategories() {
    const search = this.itemSearch.trim().toLocaleLowerCase();
    if (!search) return this.categories;
    return this.categories
      .map(category => ({
        ...category,
        items: category.items.filter(item =>
          `${item.name} ${item.description ?? ''}`.toLocaleLowerCase().includes(search))
      }))
      .filter(category => category.items.length > 0);
  }

  hasRole(...roles: string[]) {
    return this.user !== null && roles.includes(this.user.role);
  }

  private connectNotifications() {
    this.notifications.connect(this.token).then(() => {
      const refreshLiveState = () => {
        if (!this.token || !this.user) return;
        this.loadRestaurant();
        if (this.canUseKitchen) this.loadKitchenTickets();
        if (this.hasRole('Owner', 'Manager')) this.loadDailySales();
        if (this.hasRole('Cashier')) this.loadBillingSessions();
      };
      this.notifications.onReconnected(() => refreshLiveState());
      this.notifications.onClose(() => refreshLiveState());
      if (this.canManageFloor) {
        this.notifications.on('TableStatusChanged', () => this.loadTables());
        this.notifications.on('MenuItemUpdated', () => {
          if (this.canManageMenu) this.loadManagementMenu();
          else this.loadMenu();
        });
      }
      if (this.canUseKitchen) {
        this.notifications.on('OrderCreated', () => this.loadKitchenTickets());
        this.notifications.on('ItemReady', () => this.loadKitchenTickets());
      }
      if (this.canBill) {
        this.notifications.on('BillRequested', () => this.loadBillingSessions());
      }
    }).catch(() => this.message = 'Live updates are unavailable. Use refresh to check current status.');
  }

  private restoreUser() {
    this.http.get<AuthUser>(`${this.apiUrl}/auth/me`).subscribe({
      next: user => {
        this.user = user;
        this.loadRestaurant();
        if (this.canUseKitchen) this.loadKitchenTickets();
        if (this.hasRole('Owner', 'Manager')) this.loadDailySales();
        if (this.hasRole('Cashier')) this.loadBillingSessions();
        this.connectNotifications();
      },
      error: () => this.logout()
    });
  }

  login() {
    if (this.isSigningIn) return;
    this.isSigningIn = true;
    this.message = '';
    this.http.post<{ token: string; user: AuthUser }>(`${this.apiUrl}/auth/login`, {
      email: this.email.trim(),
      password: this.password
    }).subscribe({
        next: result => {
          this.token = result.token;
          this.user = result.user;
          localStorage.setItem('cafeflow_token', this.token);
          this.loadRestaurant();
          if (this.canUseKitchen) this.loadKitchenTickets();
          if (this.hasRole('Owner', 'Manager')) this.loadDailySales();
          if (this.hasRole('Cashier')) this.loadBillingSessions();
          this.connectNotifications();
          this.isSigningIn = false;
        },
        error: error => {
          this.message = this.errorMessage(error, 'Sign in failed. Check your email and password.');
          this.isSigningIn = false;
        }
      });
  }

  loadTables() {
    if (!this.restaurantId) return;
    this.http.get<Table[]>(`${this.apiUrl}/restaurants/${this.restaurantId}/tables`).subscribe({
      next: tables => this.tables = tables,
      error: error => this.message = this.errorMessage(error, 'Could not load tables.')
    });
  }

  loadRestaurant() {
    this.isLoading = true;
    this.http.get<{ id: string }[]>(`${this.apiUrl}/restaurants`).subscribe({
      next: restaurants => {
        if (!restaurants.length) {
          this.message = 'No restaurant is configured for this account.';
          this.isLoading = false;
          return;
        }
        this.restaurantId = restaurants.find(restaurant => restaurant.id === this.user?.restaurantId)?.id ??
          restaurants[0].id;
        if (this.canManageFloor) {
          this.loadTables();
          this.loadWaiters();
          if (this.canManageMenu) this.loadManagementMenu();
          else this.loadMenu();
        }
        this.isLoading = false;
      },
      error: error => {
        this.message = this.errorMessage(error, 'Could not load restaurant data.');
        this.isLoading = false;
      }
    });
  }

  loadMenu() {
    this.http.get<{ categories: Category[] }>(`${this.apiUrl}/restaurants/${this.restaurantId}/menu`).subscribe({
      next: result => this.categories = result.categories,
      error: error => this.message = this.errorMessage(error, 'Could not load the menu.')
    });
  }

  loadManagementMenu() {
    if (!this.restaurantId || !this.canManageMenu) return;
    this.http.get<{ categories: Category[] }>(
      `${this.apiUrl}/management/menu?restaurantId=${encodeURIComponent(this.restaurantId)}`
    ).subscribe({
      next: result => this.categories = result.categories,
      error: error => this.message = this.errorMessage(error, 'Could not load the editable menu.')
    });
  }

  editMenuItem(item: MenuItem) {
    this.editingMenuItem = item;
    this.menuForm = {
      name: item.name,
      description: item.description ?? '',
      price: item.price,
      isAvailable: item.isAvailable,
      preparationTime: item.preparationTime ?? 0
    };
  }

  cancelMenuEdit() {
    this.editingMenuItem = null;
  }

  saveMenuItem() {
    if (!this.canManageMenu || !this.editingMenuItem || this.isSavingMenuItem) return;
    this.isSavingMenuItem = true;
    this.http.put<MenuItem>(
      `${this.apiUrl}/management/menu/items/${this.editingMenuItem.id}`,
      this.menuForm
    ).subscribe({
      next: () => {
        this.isSavingMenuItem = false;
        this.editingMenuItem = null;
        this.message = 'Menu item updated.';
        this.loadManagementMenu();
      },
      error: error => {
        this.isSavingMenuItem = false;
        this.message = this.errorMessage(error, 'Could not update the menu item.');
      }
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
    this.qrLink = '';
    this.qrCodeImage = '';
    this.http.post<any>(`${this.apiUrl}/sessions`, {
      tableId: this.selectedTable.id,
      waiterId: this.selectedWaiterId
    }).subscribe({
      next: session => {
        this.sessionId = session.id;
        this.message = `Session opened at table ${this.selectedTable?.tableNumber}`;
        this.loadTables();
      },
      error: error => this.message = this.errorMessage(error, 'Unable to open session.')
    });
  }

  createQrLink() {
    if (!this.selectedTable || !this.sessionId) return;
    this.message = '';
    this.http.post<QrSessionToken>(
      `${this.apiUrl}/qr/tables/${this.selectedTable.id}/session-token`,
      {}
    ).subscribe({
      next: async result => {
        this.qrExpiresAt = result.expiresAt;
        this.qrLink = `${window.location.origin}/#qr=${encodeURIComponent(result.token)}`;
        try {
          this.qrCodeImage = await QRCode.toDataURL(this.qrLink, { width: 240, margin: 1 });
        } catch {
          this.message = 'QR link created, but the code could not be rendered. Copy the link below.';
        }
      },
      error: error => this.message = this.errorMessage(error, 'Unable to create a customer QR link.')
    });
  }

  loadQrMenu() {
    this.http.get<QrMenu>(`${this.apiUrl}/qr/menu`, { headers: this.qrHeaders() }).subscribe({
      next: menu => {
        this.qrTableNumber = menu.tableNumber;
        this.categories = menu.categories;
      },
      error: error => this.message = this.errorMessage(error, 'This QR ordering session is invalid or expired.')
    });
  }

  loadQrSession() {
    this.http.get<QrSessionState>(`${this.apiUrl}/qr/session`, { headers: this.qrHeaders() }).subscribe({
      next: session => {
        this.qrTableNumber = session.tableNumber;
        this.qrSessionStatus = session.status;
        this.qrOrders = session.orders;
        this.qrBillRequested = session.status !== 'Occupied';
        if (this.qrOrders.some(order => !['Served', 'Completed', 'Cancelled'].includes(order.status)))
          this.startQrStatusPolling();
      },
      error: error => this.message = this.errorMessage(error, 'This QR ordering session is invalid or expired.')
    });
  }

  placeQrOrder() {
    if (this.isQrOrderSubmitting || !this.cart.length || this.qrSessionStatus !== 'Occupied') return;
    this.message = '';
    this.isQrOrderSubmitting = true;
    this.http.post<QrOrder>(`${this.apiUrl}/qr/orders`, {
      items: this.cart.map(entry => ({
        menuItemId: entry.item.id,
        quantity: entry.quantity,
        specialInstructions: null
      })),
      specialInstructions: null
    }, { headers: this.qrHeaders() }).subscribe({
      next: order => {
        this.isQrOrderSubmitting = false;
        this.qrOrders.unshift(order);
        this.cart = [];
        this.message = `Order ${order.orderNumber} sent to the kitchen.`;
        this.startQrStatusPolling();
      },
      error: error => {
        this.isQrOrderSubmitting = false;
        this.message = this.errorMessage(error, 'Unable to place your order.');
      }
    });
  }

  requestQrBill() {
    if (this.qrSessionStatus !== 'Occupied' || !this.qrOrders.length) return;
    this.http.post<{ status: string }>(
      `${this.apiUrl}/qr/bill-request`,
      {},
      { headers: this.qrHeaders() }
    ).subscribe({
      next: result => {
        this.qrBillRequested = true;
        this.qrSessionStatus = result.status;
        this.message = `Bill requested for table ${this.qrTableNumber}.`;
      },
      error: error => this.message = this.errorMessage(error, 'Unable to request the bill.')
    });
  }

  private startQrStatusPolling() {
    if (this.qrStatusPolling) return;
    this.qrStatusPolling = timer(5000, 5000).subscribe(() => {
      const pendingOrders = this.qrOrders.filter(order =>
        !['Served', 'Completed', 'Cancelled'].includes(order.status));
      if (!pendingOrders.length) {
        this.qrStatusPolling?.unsubscribe();
        this.qrStatusPolling = undefined;
        return;
      }
      for (const order of pendingOrders) this.refreshQrOrderStatus(order);
    });
  }

  private refreshQrOrderStatus(order: QrOrder) {
    this.http.get<QrOrder>(`${this.apiUrl}/qr/orders/${order.id}`, { headers: this.qrHeaders() }).subscribe({
      next: updated => Object.assign(order, updated),
      error: error => {
        this.message = this.errorMessage(error, 'Unable to refresh order status.');
        this.qrStatusPolling?.unsubscribe();
        this.qrStatusPolling = undefined;
      }
    });
  }

  private qrHeaders() {
    return new HttpHeaders({ 'X-QR-Token': this.qrToken });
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

  qrOrderProgress(order: QrOrder) {
    if (['Ready', 'Served', 'Completed'].includes(order.status)) return 100;
    if (order.status === 'Preparing') {
      const totalItems = Math.max(order.totalItems, 1);
      const readyItems = Math.min(order.readyItems, totalItems);
      return Math.round(20 + (readyItems / totalItems) * 70);
    }
    return order.status === 'Accepted' ? 20 : 10;
  }

  qrOrderProgressLabel(order: QrOrder) {
    switch (order.status) {
      case 'Submitted':
        return 'Order received — waiting for the kitchen';
      case 'Accepted':
        return 'The kitchen accepted your order';
      case 'Preparing':
        return `${order.readyItems} of ${order.totalItems} items ready`;
      case 'Ready':
        return 'Ready from the kitchen';
      case 'Served':
      case 'Completed':
        return 'Order complete';
      case 'Cancelled':
        return 'Order cancelled';
      default:
        return order.status;
    }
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
        this.orderStatus = order.status;
        this.orderItems = [];
        this.message = `Order ${order.orderNumber} created`;
        this.cart = [];
      },
      error: error => this.message = this.errorMessage(error, 'Unable to create order.')
    });
  }

  submitOrder() {
    if (!this.orderId) return;
    this.http.put<any>(`${this.apiUrl}/orders/${this.orderId}/submit`, {}).subscribe({
      next: () => {
        this.orderStatus = 'Submitted';
        this.message = 'Order submitted to the kitchen';
        this.refreshOrderStatus();
      },
      error: error => this.message = this.errorMessage(error, 'Unable to submit order.')
    });
  }

  refreshOrderStatus() {
    if (!this.orderId) return;
    this.http.get<OrderDetails>(`${this.apiUrl}/orders/${this.orderId}`).subscribe({
      next: order => {
        this.orderStatus = order.status;
        this.orderItems = order.items;
      },
      error: error => this.message = this.errorMessage(error, 'Unable to refresh order status.')
    });
  }

  serveReadyItems() {
    if (!this.orderId) return;
    const readyItems = this.orderItems.filter(item => item.status === 'Ready');
    if (!readyItems.length) return;

    const serveNext = (index: number) => {
      if (index >= readyItems.length) {
        this.message = 'Ready items marked served';
        this.refreshOrderStatus();
        return;
      }
      this.http.put<any>(`${this.apiUrl}/orders/${this.orderId}/items/${readyItems[index].id}/serve`, {})
        .subscribe({
          next: () => serveNext(index + 1),
          error: error => this.message = this.errorMessage(error, 'Unable to mark item served.')
        });
    };
    serveNext(0);
  }

  generateInvoice() {
    if (!this.sessionId) return;
    this.http.post<Invoice>(`${this.apiUrl}/billing/invoice`, {
      sessionId: this.sessionId,
      discounts: []
    }).subscribe({
      next: invoice => {
        this.invoice = { ...invoice, status: 'Generated' };
        this.message = `Invoice ${invoice.invoiceNumber} generated`;
      },
      error: error => this.message = this.errorMessage(error, 'Unable to generate invoice.')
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
      next: () => {
        this.message = 'Payment completed.';
        if (this.invoice) this.invoice.status = 'Paid';
        if (this.hasRole('Owner', 'Manager')) this.loadDailySales();
        if (this.hasRole('Cashier')) this.loadBillingSessions();
      },
      error: error => this.message = this.errorMessage(error, 'Unable to record payment.')
    });
  }

  loadBillingSessions() {
    this.http.get<BillingSession[]>(`${this.apiUrl}/billing/sessions`).subscribe({
      next: sessions => {
        this.billingSessions = sessions;
        if (this.selectedBillingSessionId) {
          const selected = sessions.find(session => session.id === this.selectedBillingSessionId);
          if (selected) this.selectBillingSession(selected.id);
          else this.selectBillingSession('');
        }
      },
      error: error => this.message = this.errorMessage(error, 'Unable to load sessions awaiting payment.')
    });
  }

  selectBillingSession(sessionId: string) {
    this.selectedBillingSessionId = sessionId;
    const session = this.billingSessions.find(item => item.id === sessionId);
    this.sessionId = session?.id ?? '';
    this.invoice = session?.invoice ?? null;
  }

  loadKitchenTickets() {
    this.http.get<KitchenTicket[]>(`${this.apiUrl}/kitchen/tickets`).subscribe({
      next: tickets => this.kitchenTickets = tickets,
      error: error => this.message = this.errorMessage(error, 'Unable to load kitchen tickets.')
    });
  }

  markTicketReady(ticket: KitchenTicket) {
    this.http.put<any>(`${this.apiUrl}/kitchen/tickets/${ticket.ticketId}/ready`, {
      itemIds: ticket.items.map(item => item.itemId),
      markAllReady: false
    }).subscribe({
      next: () => {
        this.message = 'Kitchen ticket marked ready';
        this.loadKitchenTickets();
      },
      error: error => this.message = this.errorMessage(error, 'Unable to update kitchen ticket.')
    });
  }

  loadDailySales() {
    this.http.get<DailySales>(`${this.apiUrl}/reports/daily-sales`).subscribe({
      next: sales => this.dailySales = sales,
      error: error => this.message = this.errorMessage(error, 'Unable to load today’s sales.')
    });
  }

  closeSession() {
    if (!this.sessionId) return;
    this.http.put<any>(`${this.apiUrl}/sessions/${this.sessionId}/close`, {}).subscribe({
      next: () => {
        this.message = 'Session closed and table released';
        this.sessionId = '';
        this.selectedBillingSessionId = '';
        this.orderId = '';
        this.invoice = null;
        this.loadTables();
        if (this.hasRole('Cashier')) this.loadBillingSessions();
      },
      error: error => this.message = this.errorMessage(error, 'Unable to close session.')
    });
  }

  useDemoAccount(role: 'owner' | 'waiter' | 'kitchen' | 'cashier') {
    const emails = {
      owner: 'owner@cafeflow.local',
      waiter: 'waiter@cafeflow.local',
      kitchen: 'kitchen@cafeflow.local',
      cashier: 'cashier@cafeflow.local'
    };
    this.email = emails[role];
    this.password = 'CafeFlow123!';
    this.message = '';
  }

  logout() {
    localStorage.removeItem('cafeflow_token');
    this.token = '';
    this.user = null;
    void this.notifications.disconnect();
  }

  private errorMessage(error: unknown, fallback: string) {
    if (error instanceof HttpErrorResponse) {
      return error.error?.error?.message ?? error.error?.title ?? fallback;
    }
    return fallback;
  }
}
