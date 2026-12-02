import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { QueryValue, toParams } from '../query';

/** Small typed wrapper over HttpClient: resource URL + optional id/action segments + query object. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  get<T>(url: string, query: Record<string, QueryValue> = {}): Observable<T> {
    return this.http.get<T>(url, { params: toParams(query) });
  }

  post<T>(url: string, body: unknown = {}): Observable<T> {
    return this.http.post<T>(url, body);
  }

  put<T>(url: string, body: unknown): Observable<T> {
    return this.http.put<T>(url, body);
  }

  download(url: string, query: Record<string, QueryValue>): Observable<Blob> {
    return this.http.get(url, { params: toParams(query), responseType: 'blob' });
  }

  static path(resource: string, ...segments: (string | undefined)[]): string {
    return [resource, ...segments.filter(s => !!s)].join('/');
  }
}
