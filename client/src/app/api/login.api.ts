import { inject, Injectable } from '@angular/core';
import { Http } from './http';

@Injectable({ providedIn: 'root' })
export class LoginApi {
  private readonly http = inject(Http);

  /** Whether the server has a password at all. */
  async isRequired(): Promise<boolean> {
    return (await this.http.get<{ isRequired: boolean }>('/login')).isRequired;
  }

  logIn(password: string): Promise<void> {
    return this.http.post('/login', { password });
  }

  logOut(): Promise<void> {
    return this.http.delete('/login');
  }
}
