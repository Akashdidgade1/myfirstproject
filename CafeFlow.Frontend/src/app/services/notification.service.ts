import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private connection: signalR.HubConnection | null = null;
  get state() { return this.connection?.state; }

  async connect(token: string) {
    if (this.connection?.state === signalR.HubConnectionState.Connected) return;
    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}/notificationHub`, {
        accessTokenFactory: () => token
      })
      .withAutomaticReconnect()
      .build();

    await this.connection.start();
  }

  onReconnecting(handler: (error?: Error) => void) {
    this.connection?.onreconnecting(handler);
  }

  onReconnected(handler: (connectionId?: string) => void) {
    this.connection?.onreconnected(handler);
  }

  onClose(handler: (error?: Error) => void) {
    this.connection?.onclose(handler);
  }

  on(eventName: string, handler: (...args: any[]) => void) {
    this.connection?.on(eventName, handler);
  }

  async disconnect() {
    if (this.connection) await this.connection.stop();
    this.connection = null;
  }
}
