import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private hubConnection: signalR.HubConnection | null = null;
  private isConnected = false;
  public notifications$ = new Subject<any>();

  constructor() { }

  public startConnection() {
    if (this.isConnected || this.hubConnection) return;

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5207/notificationHub', {
        skipNegotiation: true,
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect()
      .build();

    this.hubConnection
      .start()
      .then(() => {
        console.log('SignalR Connection Started');
        this.isConnected = true;
        this.registerEvents();
        this.joinGroups();
      })
      .catch(err => console.log('Error while starting connection: ' + err));
  }

  private registerEvents() {
    this.hubConnection?.on('ReceiveNotification', (data) => {
      this.notifications$.next({
        type: data.Type,
        message: data.Message,
        appointmentId: data.AppointmentId
      });
    });
  }

  private joinGroups() {
    const role = localStorage.getItem('role');
    const userId = localStorage.getItem('userId');

    if (role === 'Admin') {
      this.hubConnection?.invoke('JoinAdminGroup');
    }

    if (userId) {
      this.hubConnection?.invoke('JoinUserGroup', userId);
    }
  }

  public stopConnection() {
    this.hubConnection?.stop();
    this.hubConnection = null;
    this.isConnected = false;
  }
}
