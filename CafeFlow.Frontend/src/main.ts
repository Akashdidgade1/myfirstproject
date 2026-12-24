import { bootstrapApplication } from '@angular/platform-browser';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { AppComponent } from './app/app.component';

bootstrapApplication(AppComponent, {
  providers: [
    provideHttpClient(withInterceptors([req => {
      const token = localStorage.getItem('cafeflow_token');
      return token
        ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
        : req;
    }]))
  ]
}).catch(error => console.error(error));
