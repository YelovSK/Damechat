import { inject, Injectable } from '@angular/core';
import { Http } from './http';
import type { DailyUsage } from './models';

@Injectable({ providedIn: 'root' })
export class UsageApi {
  private readonly http = inject(Http);

  /** All usage since a day like 2026-12-27, or since ever. */
  list(from: string | null): Promise<DailyUsage[]> {
    const utcOffset = -new Date().getTimezoneOffset();
    return this.http.get(`/usage?utcOffset=${utcOffset}` + (from ? `&from=${from}` : ''));
  }
}
