import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError, timeout, TimeoutError } from 'rxjs';

// A timeout does not retry mutations: the server may already have committed them.
export const requestTimeout: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    timeout({ each: request.body instanceof FormData ? 120_000 : 30_000 }),
    catchError((error) =>
      throwError(() =>
        error instanceof TimeoutError
          ? new HttpErrorResponse({
              status: 408,
              statusText: 'Request timed out',
              url: request.url,
            })
          : error,
      ),
    ),
  );
