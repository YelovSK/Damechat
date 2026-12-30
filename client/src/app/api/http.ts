import { HttpClient, HttpEventType } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { defer, firstValueFrom, mergeMap, type Observable } from 'rxjs';
import { eventReader } from './server-events';

@Injectable({ providedIn: 'root' })
export class Http {
  private readonly http = inject(HttpClient);

  get<T>(path: string): Promise<T> {
    return this.request<T>('GET', path);
  }

  post<T>(path: string, body: unknown = null): Promise<T> {
    return this.request<T>('POST', path, body);
  }

  put<T = void>(path: string, body?: unknown): Promise<T> {
    return this.request<T>('PUT', path, body);
  }

  delete(path: string): Promise<void> {
    return this.request<void>('DELETE', path);
  }

  /** Emits what the server answers with, event by event. Unsubscribing cancels the request. */
  stream<T>(path: string, body: unknown): Observable<T> {
    return defer(() => {
      const read = eventReader<T>();
      return this.http
        .post('/api' + path, body, { observe: 'events', reportProgress: true, responseType: 'text' })
        .pipe(mergeMap((event) => (event.type === HttpEventType.DownloadProgress ? read(event.partialText ?? '') : [])));
    });
  }

  private request<T>(method: string, path: string, body?: unknown): Promise<T> {
    return firstValueFrom(this.http.request<T>(method, '/api' + path, { body }));
  }
}

/** The endpoints that work the same for everything the user can keep a list of. */
export class Collection<TItem, TInput, TListItem = TItem> {
  constructor(
    protected readonly http: Http,
    protected readonly path: string,
  ) {}

  list(): Promise<TListItem[]> {
    return this.http.get(this.path);
  }

  get(id: number): Promise<TItem> {
    return this.http.get(`${this.path}/${id}`);
  }

  create(input: TInput): Promise<TItem> {
    return this.http.post(this.path, input);
  }

  update(id: number, input: TInput): Promise<TItem> {
    return this.http.put(`${this.path}/${id}`, input);
  }

  delete(id: number): Promise<void> {
    return this.http.delete(`${this.path}/${id}`);
  }
}

/** A collection where one item can be the default. */
export class CollectionWithDefault<TItem, TInput> extends Collection<TItem, TInput> {
  makeDefault(id: number): Promise<void> {
    return this.http.put(`${this.path}/${id}/default`);
  }
}
