import { bootstrapApplication } from '@angular/platform-browser';
import { HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { AppComponent } from './app/app.component';

bootstrapApplication(AppComponent, {
  providers: [
    provideHttpClient(withInterceptors([(req, next) => {
      const token = localStorage.getItem('cafeflow_token');
      const authorized = token
        ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
        : req;
      return next(authorized).pipe(catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          localStorage.removeItem('cafeflow_token');
        }
        return throwError(() => error);
      }));
    }]))
  ]
}).catch(error => console.error(error));
